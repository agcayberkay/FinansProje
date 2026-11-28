using FinansProje.Domain.Accounts;

namespace FinansProje.Application.Accounts;

public interface IAccountRepository
{
    /// <summary>Değiştirilmek üzere (takip edilen) hesap getirir.</summary>
    Task<Account?> GetByNumberAsync(string accountNumber, CancellationToken cancellationToken);

    /// <summary>
    /// Hesapları satır kilidiyle (SELECT ... FOR UPDATE) getirir. Kilitler her zaman ID sırasıyla alınır;
    /// böylece A→B ve B→A transferleri aynı sırada kilitlemeye çalışır ve deadlock oluşmaz.
    /// Açık bir transaction içinde çağrılmalıdır.
    /// </summary>
    Task<IReadOnlyList<Account>> GetForUpdateAsync(IReadOnlyCollection<string> accountNumbers, CancellationToken cancellationToken);

    Task<long?> GetIdByNumberAsync(string accountNumber, CancellationToken cancellationToken);

    Task<bool> ExistsByNumberAsync(string accountNumber, CancellationToken cancellationToken);

    /// <summary>Sadece okuma amaçlı (takip edilmeyen) liste.</summary>
    Task<IReadOnlyList<Account>> ListByCustomerAsync(long customerId, CancellationToken cancellationToken);
}
