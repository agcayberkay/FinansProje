using FinansProje.Application.Accounts;
using FinansProje.Application.Common;
using FluentValidation;

namespace FinansProje.Application.Reports;

public interface IReportService
{
    Task<SummaryReport> GetSummaryAsync(ReportRequest request, CancellationToken cancellationToken);
    Task<PeriodReport> GetPeriodicAsync(ReportRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<AccountMovementItem>> GetAccountMovementsAsync(ReportRequest request, CancellationToken cancellationToken);
}

internal sealed class ReportService : IReportService
{
    private const int AccountMovementLimit = 50;

    /// <summary>Gün/hafta/ay sınırları iş saat dilimine göre belirlenir (UTC gece yarısı Türkiye'de 03:00'tür).</summary>
    public static readonly TimeZoneInfo BusinessTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    private readonly IReportRepository _reports;
    private readonly IAccountRepository _accounts;
    private readonly TimeProvider _time;
    private readonly IValidator<ReportRequest> _validator;

    public ReportService(
        IReportRepository reports, IAccountRepository accounts, TimeProvider time, IValidator<ReportRequest> validator)
    {
        _reports = reports;
        _accounts = accounts;
        _time = time;
        _validator = validator;
    }

    public async Task<SummaryReport> GetSummaryAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (accountId, from, to) = await ResolveAsync(request, ReportPeriod.Monthly, cancellationToken);
        var summary = await _reports.GetSummaryAsync(accountId, from, to, cancellationToken);
        return summary with { AccountNumber = request.AccountNumber };
    }

    public async Task<PeriodReport> GetPeriodicAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var period = request.Period ?? ReportPeriod.Daily;
        var (accountId, from, to) = await ResolveAsync(request, period, cancellationToken);

        var totals = await _reports.GetPeriodTotalsAsync(accountId, period, from, to, cancellationToken);
        var items = FillEmptyPeriods(totals, period, from, to);

        return new PeriodReport(request.AccountNumber, period, from, to, items);
    }

    public async Task<IReadOnlyList<AccountMovementItem>> GetAccountMovementsAsync(
        ReportRequest request, CancellationToken cancellationToken)
    {
        var (_, from, to) = await ResolveAsync(request with { AccountNumber = null }, ReportPeriod.Monthly, cancellationToken);
        return await _reports.GetAccountMovementsAsync(from, to, AccountMovementLimit, cancellationToken);
    }

    /// <summary>Doğrular, hesabı bulur ve aralığı UTC'ye çevirir. Aralık verilmezse dönem türüne göre varsayılan.</summary>
    private async Task<(long? AccountId, DateTime FromUtc, DateTime ToUtc)> ResolveAsync(
        ReportRequest request, ReportPeriod defaultRangeFor, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        long? accountId = null;
        if (!string.IsNullOrWhiteSpace(request.AccountNumber))
        {
            accountId = await _accounts.GetIdByNumberAsync(request.AccountNumber.Trim(), cancellationToken)
                        ?? throw new NotFoundException("Hesap", request.AccountNumber);
        }

        var to = request.To?.UtcDateTime ?? _time.GetUtcNow().UtcDateTime;
        var from = request.From?.UtcDateTime ?? DefaultFrom(defaultRangeFor, to);

        return (accountId, from, to);
    }

    /// <summary>Günlük: son 30 gün, haftalık: son 12 hafta, aylık: son 12 ay (iş saat dilimine göre dönem başından).</summary>
    private static DateTime DefaultFrom(ReportPeriod period, DateTime toUtc)
    {
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(toUtc, BusinessTimeZone));
        var start = period switch
        {
            ReportPeriod.Weekly => PeriodStart(localToday, ReportPeriod.Weekly).AddDays(-7 * 11),
            ReportPeriod.Monthly => PeriodStart(localToday, ReportPeriod.Monthly).AddMonths(-11),
            _ => localToday.AddDays(-29)
        };
        return TimeZoneInfo.ConvertTimeToUtc(start.ToDateTime(TimeOnly.MinValue), BusinessTimeZone);
    }

    /// <summary>Postgres date_trunc ile aynı kural: hafta pazartesi başlar (ISO), ay ayın 1'inde.</summary>
    private static DateOnly PeriodStart(DateOnly date, ReportPeriod period) => period switch
    {
        ReportPeriod.Weekly => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
        ReportPeriod.Monthly => new DateOnly(date.Year, date.Month, 1),
        _ => date
    };

    private static DateOnly Next(DateOnly date, ReportPeriod period) => period switch
    {
        ReportPeriod.Weekly => date.AddDays(7),
        ReportPeriod.Monthly => date.AddMonths(1),
        _ => date.AddDays(1)
    };

    /// <summary>Hareket olmayan dönemler 0 ile doldurulur; grafikte boşluk/kayma olmaz.</summary>
    private static IReadOnlyList<PeriodReportItem> FillEmptyPeriods(
        IReadOnlyList<PeriodReportItem> totals, ReportPeriod period, DateTime fromUtc, DateTime toUtc)
    {
        var byStart = totals.ToDictionary(t => t.PeriodStart);
        var first = PeriodStart(DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(fromUtc, BusinessTimeZone)), period);
        var last = PeriodStart(DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(toUtc, BusinessTimeZone)), period);

        var result = new List<PeriodReportItem>();
        for (var d = first; d <= last; d = Next(d, period))
            result.Add(byStart.TryGetValue(d, out var item) ? item : new PeriodReportItem(d, 0, 0, 0, 0, 0));

        return result;
    }
}
