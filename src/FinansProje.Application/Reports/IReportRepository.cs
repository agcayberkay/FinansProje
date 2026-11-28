namespace FinansProje.Application.Reports;

/// <summary>
/// Rapor sorguları. Hesaplama veritabanında (GROUP BY / FILTER) yapılır; satırlar belleğe çekilmez.
/// </summary>
public interface IReportRepository
{
    Task<SummaryReport> GetSummaryAsync(long? accountId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    /// <summary>Sadece hareket olan dönemleri döner; boş dönemler servis tarafında doldurulur.</summary>
    Task<IReadOnlyList<PeriodReportItem>> GetPeriodTotalsAsync(
        long? accountId, ReportPeriod period, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccountMovementItem>> GetAccountMovementsAsync(
        DateTime fromUtc, DateTime toUtc, int limit, CancellationToken cancellationToken);
}
