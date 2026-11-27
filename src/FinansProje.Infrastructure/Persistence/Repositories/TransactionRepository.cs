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
