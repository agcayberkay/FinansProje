using FinansProje.Application.Common;
using FinansProje.Domain.Customers;
using FluentValidation;

namespace FinansProje.Application.Customers;

public interface ICustomerService
{
    Task<CustomerResponse> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken);
    Task<CustomerResponse> UpdateAsync(long id, UpdateCustomerRequest request, CancellationToken cancellationToken);
    Task<CustomerResponse> SetStatusAsync(long id, UpdateStatusRequest request, CancellationToken cancellationToken);
    Task<CustomerResponse> GetByIdAsync(long id, CancellationToken cancellationToken);
    Task<PagedResult<CustomerResponse>> ListAsync(PageRequest page, CancellationToken cancellationToken);
}

internal sealed class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _time;
    private readonly IValidator<CreateCustomerRequest> _createValidator;
    private readonly IValidator<UpdateCustomerRequest> _updateValidator;
    private readonly IValidator<UpdateStatusRequest> _statusValidator;

    public CustomerService(
        ICustomerRepository customers,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        IValidator<CreateCustomerRequest> createValidator,
        IValidator<UpdateCustomerRequest> updateValidator,
        IValidator<UpdateStatusRequest> statusValidator)
    {
        _customers = customers;
        _unitOfWork = unitOfWork;
        _time = time;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<CustomerResponse> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        // Ön kontrol anlamlı hata mesajı içindir; eşzamanlı isteklerde asıl garanti DB'deki unique indekstir.
        if (await _customers.ExistsByNationalIdAsync(request.NationalId, cancellationToken))
            throw new ConflictException("NATIONAL_ID_EXISTS", "Bu TC kimlik numarasıyla kayıtlı bir müşteri var.");

        await EnsureEmailAvailableAsync(request.Email, null, cancellationToken);

        var customer = Customer.Create(
            request.FirstName, request.LastName, request.NationalId, request.Email, request.Phone, Now);

        _customers.Add(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CustomerResponse.From(customer);
    }

    public async Task<CustomerResponse> UpdateAsync(long id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var customer = await GetCustomerAsync(id, cancellationToken);
        await EnsureEmailAvailableAsync(request.Email, id, cancellationToken);

        customer.Update(request.FirstName, request.LastName, request.Email, request.Phone, Now);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CustomerResponse.From(customer);
    }

    public async Task<CustomerResponse> SetStatusAsync(long id, UpdateStatusRequest request, CancellationToken cancellationToken)
    {
        await _statusValidator.ValidateAndThrowAsync(request, cancellationToken);

        var customer = await GetCustomerAsync(id, cancellationToken);

        if (request.IsActive!.Value)
            customer.Activate(Now);
        else
            customer.Deactivate(Now);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CustomerResponse.From(customer);
    }

    public async Task<CustomerResponse> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        CustomerResponse.From(await GetCustomerAsync(id, cancellationToken));

    public async Task<PagedResult<CustomerResponse>> ListAsync(PageRequest page, CancellationToken cancellationToken)
    {
        var result = await _customers.ListAsync(page, cancellationToken);
        return result.Map(CustomerResponse.From);
    }

    private async Task<Customer> GetCustomerAsync(long id, CancellationToken cancellationToken) =>
        await _customers.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Müşteri", id);

    private async Task EnsureEmailAvailableAsync(string email, long? excludeId, CancellationToken cancellationToken)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (await _customers.ExistsByEmailAsync(normalized, excludeId, cancellationToken))
            throw new ConflictException("EMAIL_EXISTS", "Bu e-posta adresiyle kayıtlı bir müşteri var.");
    }
}
