using FinansProje.Application.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinansProje.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
    /// <summary>
    /// Bir satır kilidi en fazla bu kadar beklenir; aşılırsa istek asılı kalmaz, 409 ile "tekrar deneyin" döner.
    /// </summary>
    private const string SetLockTimeoutSql = "SET LOCAL lock_timeout = '5s'";

    private readonly FinansDbContext _db;

    public UnitOfWork(FinansDbContext db)
    {
        _db = db;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                                           {
                                               SqlState: PostgresErrorCodes.UniqueViolation
                                           } pg)
        {
            // Sağlayıcıya özgü hata, Application'ın anladığı bir hataya çevrilir (→ 409).
            throw new DuplicateKeyException(pg.ConstraintName, ex);
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        // Postgres varsayılanı READ COMMITTED: FOR UPDATE ile kilidi alan işlem satırın en güncel hâlini okur.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // SET LOCAL: sadece bu transaction için geçerli, bağlantı havuzuna geri dönen bağlantıyı etkilemez.
            await _db.Database.ExecuteSqlRawAsync(SetLockTimeoutSql, cancellationToken);

            var result = await action(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            // Transaction dispose edilince ROLLBACK olur. Bellekte kalan (yarım) değişiklikler de atılır.
            _db.ChangeTracker.Clear();

            if (FindPostgresException(ex)?.SqlState is PostgresErrorCodes.DeadlockDetected
                                                     or PostgresErrorCodes.LockNotAvailable)
                throw new ConcurrencyConflictException(ex);

            throw;
        }
    }

    private static PostgresException? FindPostgresException(Exception? ex)
    {
        while (ex is not null)
        {
            if (ex is PostgresException pg)
                return pg;
            ex = ex.InnerException;
        }

        return null;
    }
}
