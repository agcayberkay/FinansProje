using FinansProje.Domain.Accounts;

namespace FinansProje.Application.Accounts;

public interface IAccountRepository
{
    /// <summary>Değiştirilmek üzere (takip edilen) hesap getirir.</summary>
    Task<Account?> GetByNumberAsync(string accountNumber, CancellationToken cancellationToken);

    Task<bool> ExistsByNumberAsync(string accountNumber, CancellationToken cancellationToken);

    /// <summary>Sadece okuma amaçlı (takip edilmeyen) liste.</summary>
    Task<IReadOnlyList<Account>> ListByCustomerAsync(long customerId, CancellationToken cancellationToken);
}
