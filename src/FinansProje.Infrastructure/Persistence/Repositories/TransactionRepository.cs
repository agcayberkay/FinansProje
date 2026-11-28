using FinansProje.Application.Common;
using FinansProje.Application.Transactions;
using FinansProje.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace FinansProje.Infrastructure.Persistence.Repositories;

internal sealed class TransactionRepository : ITransactionRepository
{
    private readonly FinansDbContext _db;

    public TransactionRepository(FinansDbContext db)
    {
        _db = db;
    }

    public void Add(FinancialTransaction transaction) => _db.Transactions.Add(transaction);

    public Task<TransactionResponse?> GetDetailsAsync(Guid transactionNo, CancellationToken cancellationToken) =>
        ProjectDetails(_db.Transactions.Where(t => t.TransactionNo == transactionNo))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<TransactionListItem>> ListAsync(
        TransactionFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var query = _db.Transactions.AsNoTracking();

        // Hesap filtresi: ix_transactions_source_account_id_created_at ve ..._target_... indeksleri (BitmapOr).
        if (filter.AccountId is { } accountId)
            query = query.Where(t => t.SourceAccountId == accountId || t.TargetAccountId == accountId);

        if (filter.FromUtc is { } from)
            query = query.Where(t => t.CreatedAt >= from);
        if (filter.ToUtc is { } to)
            query = query.Where(t => t.CreatedAt <= to);
        if (filter.Type is { } type)
            query = query.Where(t => t.Type == type);
        if (filter.Status is { } status)
            query = query.Where(t => t.Status == status);
        if (filter.MinAmount is { } min)
            query = query.Where(t => t.Amount >= min);
        if (filter.MaxAmount is { } max)
            query = query.Where(t => t.Amount <= max);

        var total = await query.CountAsync(cancellationToken);

        // Sıralama sabit bir ikinci anahtarla (Id) tamamlanır; aynı tarih/tutardaki kayıtlar sayfalar arasında kaymaz.
        var ordered = (filter.SortBy, filter.Descending) switch
        {
            (TransactionSortField.Amount, true) => query.OrderByDescending(t => t.Amount).ThenByDescending(t => t.Id),
            (TransactionSortField.Amount, false) => query.OrderBy(t => t.Amount).ThenBy(t => t.Id),
            (_, true) => query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id),
            (_, false) => query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id)
        };

        var items = await ordered
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(t => new TransactionListItem(
                t.TransactionNo,
                t.Type,
                t.Status,
                t.Amount,
                _db.Accounts.Where(a => a.Id == t.SourceAccountId).Select(a => a.AccountNumber).FirstOrDefault(),
                _db.Accounts.Where(a => a.Id == t.TargetAccountId).Select(a => a.AccountNumber).FirstOrDefault(),
                t.Description,
                t.FailureCode,
                t.CreatedAt,
                t.CompletedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<TransactionListItem>(items, page.Page, page.PageSize, total);
    }

    public Task<TransactionResponse?> GetDetailsByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        ProjectDetails(_db.Transactions.Where(t => t.IdempotencyKey == idempotencyKey))
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Entity'yi belleğe almadan doğrudan DTO'ya projeksiyon: sadece gereken kolonlar çekilir,
    /// hesap numaraları ve ledger kayıtları tek sorguda gelir.
    /// </summary>
    private IQueryable<TransactionResponse?> ProjectDetails(IQueryable<FinancialTransaction> query) =>
        query.AsNoTracking().Select(t => new TransactionResponse(
            t.TransactionNo,
            t.Type,
            t.Status,
            t.Amount,
            _db.Accounts.Where(a => a.Id == t.SourceAccountId).Select(a => a.AccountNumber).FirstOrDefault(),
            _db.Accounts.Where(a => a.Id == t.TargetAccountId).Select(a => a.AccountNumber).FirstOrDefault(),
            t.Description,
            t.FailureCode,
            t.FailureReason,
            t.CreatedAt,
            t.CompletedAt,
            t.Entries
                .OrderBy(e => e.Id)
                .Select(e => new LedgerEntryResponse(
                    _db.Accounts.Where(a => a.Id == e.AccountId).Select(a => a.AccountNumber).First(),
                    e.Direction,
                    e.Amount,
                    e.BalanceAfter,
                    e.CreatedAt))
                .ToList()));
}
