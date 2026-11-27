using FinansProje.Application.Common;
using FinansProje.Application.Customers;
using FinansProje.Domain.Accounts;
using FluentValidation;

namespace FinansProje.Application.Accounts;

public interface IAccountService
{
    Task<AccountResponse> OpenAsync(long customerId, CancellationToken cancellationToken);
    Task<AccountResponse> GetByNumberAsync(string accountNumber, CancellationToken cancellationToken);
    Task<IReadOnlyList<AccountResponse>> ListByCustomerAsync(long customerId, CancellationToken cancellationToken);
    Task<AccountResponse> SetStatusAsync(string accountNumber, UpdateStatusRequest request, CancellationToken cancellationToken);
}

internal sealed class AccountService : IAccountService
{
    /// <summary>16 haneli rastgele numarada çakışma ihtimali çok düşük; yine de sınırlı sayıda yeniden denenir.</summary>
    private const int MaxNumberAttempts = 3;

    private readonly IAccountRepository _accounts;
    private readonly ICustomerRepository _customers;
    private readonly IAccountNumberGenerator _numberGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _time;
    private readonly IValidator<UpdateStatusRequest> _statusValidator;

    public AccountService(
        IAccountRepository accounts,
        ICustomerRepository customers,
        IAccountNumberGenerator numberGenerator,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        IValidator<UpdateStatusRequest> statusValidator)
    {
        _accounts = accounts;
        _customers = customers;
        _numberGenerator = numberGenerator;
        _unitOfWork = unitOfWork;
        _time = time;
        _statusValidator = statusValidator;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<AccountResponse> OpenAsync(long customerId, CancellationToken cancellationToken)
    {
        var customer = await _customers.GetByIdAsync(customerId, cancellationToken)
                       ?? throw new NotFoundException("Müşteri", customerId);

        var accountNumber = await GenerateUniqueNumberAsync(cancellationToken);

        // "Pasif müşteriye hesap açılamaz" kuralı Customer.OpenAccount içinde.
        var account = customer.OpenAccount(accountNumber, Now);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return AccountResponse.From(account);
    }

    public async Task<AccountResponse> GetByNumberAsync(string accountNumber, CancellationToken cancellationToken) =>
        AccountResponse.From(await GetAccountAsync(accountNumber, cancellationToken));

    public async Task<IReadOnlyList<AccountResponse>> ListByCustomerAsync(long customerId, CancellationToken cancellationToken)
    {
        if (!await _customers.ExistsAsync(customerId, cancellationToken))
            throw new NotFoundException("Müşteri", customerId);

        var accounts = await _accounts.ListByCustomerAsync(customerId, cancellationToken);
        return accounts.Select(AccountResponse.From).ToList();
    }

    public async Task<AccountResponse> SetStatusAsync(
        string accountNumber, UpdateStatusRequest request, CancellationToken cancellationToken)
    {
        await _statusValidator.ValidateAndThrowAsync(request, cancellationToken);

        var account = await GetAccountAsync(accountNumber, cancellationToken);

        if (request.IsActive!.Value)
            account.Activate(Now);
        else
            account.Deactivate(Now);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AccountResponse.From(account);
    }

    private async Task<Account> GetAccountAsync(string accountNumber, CancellationToken cancellationToken) =>
        await _accounts.GetByNumberAsync(accountNumber, cancellationToken)
        ?? throw new NotFoundException("Hesap", accountNumber);

    private async Task<string> GenerateUniqueNumberAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxNumberAttempts; attempt++)
        {
            var candidate = _numberGenerator.Generate();
            if (!await _accounts.ExistsByNumberAsync(candidate, cancellationToken))
                return candidate;
        }

        throw new InvalidOperationException("Benzersiz hesap numarası üretilemedi.");
    }
}
