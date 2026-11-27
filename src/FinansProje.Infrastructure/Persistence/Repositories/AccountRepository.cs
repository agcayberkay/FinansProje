using FinansProje.Application.Accounts;
using FinansProje.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace FinansProje.Infrastructure.Persistence.Repositories;

internal sealed class AccountRepository : IAccountRepository
{
    private readonly FinansDbContext _db;

    public AccountRepository(FinansDbContext db)
    {
        _db = db;
    }

    public Task<Account?> GetByNumberAsync(string accountNumber, CancellationToken cancellationToken) =>
        _db.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, cancellationToken);

    public Task<bool> ExistsByNumberAsync(string accountNumber, CancellationToken cancellationToken) =>
        _db.Accounts.AnyAsync(a => a.AccountNumber == accountNumber, cancellationToken);

    public async Task<IReadOnlyList<Account>> ListByCustomerAsync(long customerId, CancellationToken cancellationToken) =>
        await _db.Accounts
            .AsNoTracking()
            .Where(a => a.CustomerId == customerId) // ix_accounts_customer_id
            .OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);
}
