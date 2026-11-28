using FinansProje.Application.Reports;
using Microsoft.EntityFrameworkCore;

namespace FinansProje.Infrastructure.Persistence.Repositories;

/// <summary>
/// Raporlar ham SQL ile yazıldı: tek geçişte koşullu toplamlar (FILTER), saat dilimine göre dönemleme
/// (date_trunc + AT TIME ZONE) ve UNION gerektirmeyen ledger tabanlı hesap raporu.
/// Tüm değerler parametre olarak gider (FormattableString → SQL parametresi); SQL injection yok.
/// Satırlar belleğe çekilmez; veritabanı sadece sonuç satırlarını döner.
/// </summary>
internal sealed class ReportRepository : IReportRepository
{
    private const string BusinessTimeZone = "Europe/Istanbul";

    private readonly FinansDbContext _db;

    public ReportRepository(FinansDbContext db)
    {
        _db = db;
    }

    public async Task<SummaryReport> GetSummaryAsync(
        long? accountId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        // Hesap verilmezse: giriş = yatırma, çıkış = çekme (transfer sistem içi para hareketi).
        // Hesap verilirse: giriş = hesaba gelen (yatırma + gelen transfer), çıkış = hesaptan giden.
        var row = await _db.Database.SqlQuery<SummaryRow>($"""
            SELECT
                COALESCE(SUM(amount) FILTER (WHERE status = 'Completed' AND
                    CASE WHEN {accountId}::bigint IS NULL THEN type = 'Deposit'
                         ELSE target_account_id = {accountId}::bigint END), 0)     AS total_inflow,
                COALESCE(SUM(amount) FILTER (WHERE status = 'Completed' AND
                    CASE WHEN {accountId}::bigint IS NULL THEN type = 'Withdrawal'
                         ELSE source_account_id = {accountId}::bigint END), 0)     AS total_outflow,
                COALESCE(SUM(amount) FILTER (WHERE status = 'Completed' AND type = 'Transfer'), 0) AS transfer_volume,
                COUNT(*) FILTER (WHERE type = 'Deposit')::int       AS deposit_count,
                COUNT(*) FILTER (WHERE type = 'Withdrawal')::int    AS withdrawal_count,
                COUNT(*) FILTER (WHERE type = 'Transfer')::int      AS transfer_count,
                COUNT(*) FILTER (WHERE status = 'Completed')::int   AS completed_count,
                COUNT(*) FILTER (WHERE status = 'Failed')::int      AS failed_count
            FROM transactions
            WHERE created_at >= {fromUtc} AND created_at <= {toUtc}
              AND ({accountId}::bigint IS NULL
                   OR source_account_id = {accountId}::bigint
                   OR target_account_id = {accountId}::bigint)
            """).SingleAsync(cancellationToken);

        var failures = await _db.Database.SqlQuery<FailureRow>($"""
            SELECT failure_code AS code, COUNT(*)::int AS count
            FROM transactions
            WHERE status = 'Failed'
              AND created_at >= {fromUtc} AND created_at <= {toUtc}
              AND ({accountId}::bigint IS NULL
                   OR source_account_id = {accountId}::bigint
                   OR target_account_id = {accountId}::bigint)
            GROUP BY failure_code
            ORDER BY count DESC
            """).ToListAsync(cancellationToken);

        var total = row.CompletedCount + row.FailedCount;
        var successRate = total == 0 ? 0m : Math.Round(row.CompletedCount * 100m / total, 2);

        return new SummaryReport(
            null, fromUtc, toUtc,
            row.TotalInflow, row.TotalOutflow, row.TotalInflow - row.TotalOutflow, row.TransferVolume,
            row.DepositCount, row.WithdrawalCount, row.TransferCount,
            row.CompletedCount, row.FailedCount, successRate,
            failures.Select(f => new FailureStat(f.Code ?? "UNKNOWN", f.Count)).ToList());
    }

    public async Task<IReadOnlyList<PeriodReportItem>> GetPeriodTotalsAsync(
        long? accountId, ReportPeriod period, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        // Dönem birimi enum'dan sabit bir değere çevrilir ve parametre olarak gider (kullanıcı metni SQL'e girmez).
        var unit = period switch
        {
            ReportPeriod.Weekly => "week",
            ReportPeriod.Monthly => "month",
            _ => "day"
        };

        // created_at UTC tutulur; dönem sınırları iş saat dilimine göre (Türkiye) hesaplanır.
        var rows = await _db.Database.SqlQuery<PeriodRow>($"""
            SELECT
                date_trunc({unit}, created_at AT TIME ZONE {BusinessTimeZone})  AS period_start,
                COALESCE(SUM(amount) FILTER (WHERE status = 'Completed' AND
                    CASE WHEN {accountId}::bigint IS NULL THEN type = 'Deposit'
                         ELSE target_account_id = {accountId}::bigint END), 0)     AS inflow,
                COALESCE(SUM(amount) FILTER (WHERE status = 'Completed' AND
                    CASE WHEN {accountId}::bigint IS NULL THEN type = 'Withdrawal'
                         ELSE source_account_id = {accountId}::bigint END), 0)     AS outflow,
                COALESCE(SUM(amount) FILTER (WHERE status = 'Completed' AND type = 'Transfer'), 0) AS transfer_volume,
                COUNT(*) FILTER (WHERE status = 'Completed')::int  AS completed_count,
                COUNT(*) FILTER (WHERE status = 'Failed')::int     AS failed_count
            FROM transactions
            WHERE created_at >= {fromUtc} AND created_at <= {toUtc}
              AND ({accountId}::bigint IS NULL
                   OR source_account_id = {accountId}::bigint
                   OR target_account_id = {accountId}::bigint)
            GROUP BY 1
            ORDER BY 1
            """).ToListAsync(cancellationToken);

        return rows.Select(r => new PeriodReportItem(
            DateOnly.FromDateTime(r.PeriodStart), r.Inflow, r.Outflow, r.TransferVolume,
            r.CompletedCount, r.FailedCount)).ToList();
    }

    public async Task<IReadOnlyList<AccountMovementItem>> GetAccountMovementsAsync(
        DateTime fromUtc, DateTime toUtc, int limit, CancellationToken cancellationToken)
    {
        // Ledger sadece gerçekleşen hareketleri içerir; Credit = giriş, Debit = çıkış.
        // ix_ledger_entries_account_id_created_at; GROUP BY PK'ler (a.id, c.id) diğer kolonları kapsar.
        var rows = await _db.Database.SqlQuery<AccountMovementRow>($"""
            SELECT
                a.account_number,
                c.first_name || ' ' || c.last_name                                   AS customer_name,
                COALESCE(SUM(l.amount) FILTER (WHERE l.direction = 'Credit'), 0)     AS inflow,
                COALESCE(SUM(l.amount) FILTER (WHERE l.direction = 'Debit'), 0)      AS outflow,
                COUNT(*)::int                                                        AS movement_count,
                a.balance                                                            AS current_balance
            FROM ledger_entries l
            JOIN accounts a  ON a.id = l.account_id
            JOIN customers c ON c.id = a.customer_id
            WHERE l.created_at >= {fromUtc} AND l.created_at <= {toUtc}
            GROUP BY a.id, c.id
            ORDER BY SUM(l.amount) DESC
            LIMIT {limit}
            """).ToListAsync(cancellationToken);

        return rows.Select(r => new AccountMovementItem(
            r.AccountNumber, r.CustomerName, r.Inflow, r.Outflow, r.Inflow - r.Outflow,
            r.MovementCount, r.CurrentBalance)).ToList();
    }

    // SqlQuery<T> sonuç tipleri: kolon adları snake_case (adlandırma kuralı) ile eşleşir.
    private sealed class SummaryRow
    {
        public decimal TotalInflow { get; set; }
        public decimal TotalOutflow { get; set; }
        public decimal TransferVolume { get; set; }
        public int DepositCount { get; set; }
        public int WithdrawalCount { get; set; }
        public int TransferCount { get; set; }
        public int CompletedCount { get; set; }
        public int FailedCount { get; set; }
    }

    private sealed class FailureRow
    {
        public string? Code { get; set; }
        public int Count { get; set; }
    }

    private sealed class PeriodRow
    {
        public DateTime PeriodStart { get; set; }
        public decimal Inflow { get; set; }
        public decimal Outflow { get; set; }
        public decimal TransferVolume { get; set; }
        public int CompletedCount { get; set; }
        public int FailedCount { get; set; }
    }

    private sealed class AccountMovementRow
    {
        public string AccountNumber { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public decimal Inflow { get; set; }
        public decimal Outflow { get; set; }
        public int MovementCount { get; set; }
        public decimal CurrentBalance { get; set; }
    }
}
