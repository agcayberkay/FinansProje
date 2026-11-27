using FinansProje.Application.Common;
using FinansProje.Domain.Customers;

namespace FinansProje.Application.Customers;

public interface ICustomerRepository
{
    /// <summary>Değiştirilmek üzere (takip edilen) müşteri getirir.</summary>
    Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(long id, CancellationToken cancellationToken);

    Task<bool> ExistsByNationalIdAsync(string nationalId, CancellationToken cancellationToken);

    /// <param name="excludeCustomerId">Güncellemede müşterinin kendi e-postası çakışma sayılmasın diye.</param>
    Task<bool> ExistsByEmailAsync(string email, long? excludeCustomerId, CancellationToken cancellationToken);

    Task<PagedResult<Customer>> ListAsync(PageRequest page, CancellationToken cancellationToken);

    void Add(Customer customer);
}
