using FluentValidation;

namespace FinansProje.Application.Reports;

public enum ReportPeriod
{
    Daily,
    Weekly,
    Monthly
}

/// <summary>
/// Rapor parametreleri. Tarihler offset'li ISO-8601; verilmezse dönem türüne göre varsayılan aralık kullanılır.
/// accountNumber verilirse rapor o hesabın bakış açısıyla hesaplanır (giriş = hesaba gelen, çıkış = hesaptan giden).
/// </summary>
public sealed record ReportRequest
{
    public string? AccountNumber { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public ReportPeriod? Period { get; init; }
}

public sealed class ReportRequestValidator : AbstractValidator<ReportRequest>
{
    /// <summary>Tek istekte taranabilecek en uzun aralık (gün): raporun maliyetini sınırlar.</summary>
    public const int MaxRangeDays = 3 * 366;

    public ReportRequestValidator()
    {
        RuleFor(x => x.Period).IsInEnum();
        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || x.From <= x.To)
            .WithName("To").WithMessage("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || (x.To.Value - x.From.Value).TotalDays <= MaxRangeDays)
            .WithName("To").WithMessage($"Rapor aralığı en fazla {MaxRangeDays} gün olabilir.");
    }
}

/// <summary>Hesap verilmezse: giriş = yatırılan, çıkış = çekilen (transferler sistem içi). Hesap verilirse: hesaba göre.</summary>
public sealed record SummaryReport(
    string? AccountNumber,
    DateTime FromUtc,
    DateTime ToUtc,
    decimal TotalInflow,
    decimal TotalOutflow,
    decimal NetFlow,
    decimal TransferVolume,
    int DepositCount,
    int WithdrawalCount,
    int TransferCount,
    int CompletedCount,
    int FailedCount,
    decimal SuccessRate,
    IReadOnlyList<FailureStat> FailuresByCode);

public sealed record FailureStat(string Code, int Count);

/// <summary>Bir dönemin (gün/hafta/ay) toplamları. PeriodStart Türkiye saatine göre dönemin ilk günüdür.</summary>
public sealed record PeriodReportItem(
    DateOnly PeriodStart,
    decimal Inflow,
    decimal Outflow,
    decimal TransferVolume,
    int CompletedCount,
    int FailedCount);

public sealed record PeriodReport(
    string? AccountNumber,
    ReportPeriod Period,
    DateTime FromUtc,
    DateTime ToUtc,
    IReadOnlyList<PeriodReportItem> Items);

/// <summary>Hesap bazlı finansal hareket satırı (ledger'dan: sadece gerçekleşen hareketler).</summary>
public sealed record AccountMovementItem(
    string AccountNumber,
    string CustomerName,
    decimal Inflow,
    decimal Outflow,
    decimal Net,
    int MovementCount,
    decimal CurrentBalance);
