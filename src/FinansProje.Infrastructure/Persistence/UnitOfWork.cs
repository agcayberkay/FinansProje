using FinansProje.Application.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinansProje.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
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
}
