using FinansProje.Application.Common;
using FinansProje.Application.Customers;
using FinansProje.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace FinansProje.Infrastructure.Persistence.Repositories;

internal sealed class CustomerRepository : ICustomerRepository
{
    private readonly FinansDbContext _db;

    public CustomerRepository(FinansDbContext db)
    {
        _db = db;
    }

    public Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        _db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(long id, CancellationToken cancellationToken) =>
        _db.Customers.AnyAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsByNationalIdAsync(string nationalId, CancellationToken cancellationToken) =>
        _db.Customers.AnyAsync(c => c.NationalId == nationalId, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, long? excludeCustomerId, CancellationToken cancellationToken) =>
        _db.Customers.AnyAsync(
            c => c.Email == email && (excludeCustomerId == null || c.Id != excludeCustomerId),
            cancellationToken);

    public async Task<PagedResult<Customer>> ListAsync(PageRequest page, CancellationToken cancellationToken)
    {
        // Sadece okuma: change tracker'a eklenmez (daha az bellek, daha hızlı).
        var query = _db.Customers.AsNoTracking();

        var total = await query.CountAsync(cancellationToken);

        // Sabit sıralama olmadan sayfalama tutarsız olur (aynı kayıt iki sayfada görünebilir).
        var items = await query
            .OrderBy(c => c.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Customer>(items, page.Page, page.PageSize, total);
    }

    public void Add(Customer customer) => _db.Customers.Add(customer);
}
