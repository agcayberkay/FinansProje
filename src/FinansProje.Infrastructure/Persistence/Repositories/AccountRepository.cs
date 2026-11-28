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

    public async Task<IReadOnlyList<Account>> GetForUpdateAsync(
        IReadOnlyCollection<string> accountNumbers, CancellationToken cancellationToken)
    {
        var numbers = accountNumbers.Distinct().ToArray();

        // ORDER BY id: Postgres satırları bu sırayla kilitler. İki transfer aynı hesapları her zaman aynı
        // sırayla kilitlemeye çalıştığı için döngüsel bekleme (deadlock) oluşamaz.
        // FromSql parametreleri SQL parametresine çevirir (SQL injection yok).
        return await _db.Accounts
            .FromSql($"SELECT * FROM accounts WHERE account_number = ANY({numbers}) ORDER BY id FOR UPDATE")
            .ToListAsync(cancellationToken);
    }

    public Task<long?> GetIdByNumberAsync(string accountNumber, CancellationToken cancellationToken) =>
        _db.Accounts
            .Where(a => a.AccountNumber == accountNumber)
            .Select(a => (long?)a.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> ExistsByNumberAsync(string accountNumber, CancellationToken cancellationToken) =>
        _db.Accounts.AnyAsync(a => a.AccountNumber == accountNumber, cancellationToken);

    public async Task<IReadOnlyList<Account>> ListByCustomerAsync(long customerId, CancellationToken cancellationToken) =>
        await _db.Accounts
            .AsNoTracking()
            .Where(a => a.CustomerId == customerId) // ix_accounts_customer_id
            .OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);
}
