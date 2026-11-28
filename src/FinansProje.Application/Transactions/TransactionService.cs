using FinansProje.Application.Common;
using FinansProje.Application.Accounts;
using FinansProje.Domain.Accounts;
using FinansProje.Domain.Common;
using FinansProje.Domain.Transactions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace FinansProje.Application.Transactions;

public interface ITransactionService
{
    Task<TransactionResult> DepositAsync(AccountOperationRequest request, string? idempotencyKey, CancellationToken cancellationToken);
    Task<TransactionResult> WithdrawAsync(AccountOperationRequest request, string? idempotencyKey, CancellationToken cancellationToken);
    Task<TransactionResult> TransferAsync(TransferRequest request, string? idempotencyKey, CancellationToken cancellationToken);
    Task<TransactionResponse> GetAsync(Guid transactionNo, CancellationToken cancellationToken);
    Task<PagedResult<TransactionListItem>> ListAsync(TransactionHistoryRequest request, CancellationToken cancellationToken);
}

internal sealed class TransactionService : ITransactionService
{
    private const int MaxIdempotencyKeyLength = 100;
    private const string IdempotencyKeyConstraint = "ix_transactions_idempotency_key";

    private readonly IAccountRepository _accounts;
    private readonly ITransactionRepository _transactions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _time;
    private readonly IValidator<AccountOperationRequest> _operationValidator;
    private readonly IValidator<TransferRequest> _transferValidator;
    private readonly IValidator<TransactionHistoryRequest> _historyValidator;
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(
        ILogger<TransactionService> logger,
        IAccountRepository accounts,
        ITransactionRepository transactions,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        IValidator<AccountOperationRequest> operationValidator,
        IValidator<TransferRequest> transferValidator,
        IValidator<TransactionHistoryRequest> historyValidator)
    {
        _accounts = accounts;
        _transactions = transactions;
        _unitOfWork = unitOfWork;
        _time = time;
        _operationValidator = operationValidator;
        _transferValidator = transferValidator;
        _historyValidator = historyValidator;
        _logger = logger;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<TransactionResult> DepositAsync(
        AccountOperationRequest request, string? idempotencyKey, CancellationToken cancellationToken)
    {
        await _operationValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await ExecuteAsync(
            new Operation(TransactionType.Deposit, null, request.AccountNumber, request.Amount, request.Description),
            idempotencyKey, cancellationToken);
    }

    public async Task<TransactionResult> WithdrawAsync(
        AccountOperationRequest request, string? idempotencyKey, CancellationToken cancellationToken)
    {
        await _operationValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await ExecuteAsync(
            new Operation(TransactionType.Withdrawal, request.AccountNumber, null, request.Amount, request.Description),
            idempotencyKey, cancellationToken);
    }

    public async Task<TransactionResult> TransferAsync(
        TransferRequest request, string? idempotencyKey, CancellationToken cancellationToken)
    {
        await _transferValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await ExecuteAsync(
            new Operation(TransactionType.Transfer, request.SourceAccountNumber, request.TargetAccountNumber,
                request.Amount, request.Description),
            idempotencyKey, cancellationToken);
    }

    public async Task<TransactionResponse> GetAsync(Guid transactionNo, CancellationToken cancellationToken) =>
        await _transactions.GetDetailsAsync(transactionNo, cancellationToken)
        ?? throw new NotFoundException("İşlem", transactionNo);

    public async Task<PagedResult<TransactionListItem>> ListAsync(
        TransactionHistoryRequest request, CancellationToken cancellationToken)
    {
        await _historyValidator.ValidateAndThrowAsync(request, cancellationToken);

        long? accountId = null;
        if (!string.IsNullOrWhiteSpace(request.AccountNumber))
        {
            accountId = await _accounts.GetIdByNumberAsync(request.AccountNumber.Trim(), cancellationToken)
                        ?? throw new NotFoundException("Hesap", request.AccountNumber);
        }

        var filter = new TransactionFilter(
            accountId,
            request.From?.UtcDateTime,
            request.To?.UtcDateTime,
            request.Type,
            request.Status,
            request.MinAmount,
            request.MaxAmount,
            string.Equals(request.SortBy, "amount", StringComparison.OrdinalIgnoreCase)
                ? TransactionSortField.Amount
                : TransactionSortField.CreatedAt,
            Descending: !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase));

        return await _transactions.ListAsync(filter, new PageRequest(request.Page, request.PageSize), cancellationToken);
    }

    /// <summary>Üç işlem türünün ortak akışı.</summary>
    private sealed record Operation(
        TransactionType Type, string? SourceAccountNumber, string? TargetAccountNumber, decimal Amount, string? Description);

    private async Task<TransactionResult> ExecuteAsync(
        Operation operation, string? idempotencyKey, CancellationToken cancellationToken)
    {
        var key = ValidateIdempotencyKey(idempotencyKey);

        // 1) Aynı key ile daha önce işlem yapıldıysa yenisini açma, ilk sonucu dön.
        var existing = await _transactions.GetDetailsByIdempotencyKeyAsync(key, cancellationToken);
        if (existing is not null)
            return Replay(existing, operation);

        try
        {
            // 2) Kilitle → uygula → kaydet; hepsi tek DB transaction'ında.
            var response = await _unitOfWork.ExecuteInTransactionAsync(
                ct => ProcessAsync(operation, key, ct), cancellationToken);

            // Yapılandırılmış log (commit sonrası): alanlar ayrı ayrı aranabilir. Kişisel veri (TCKN, ad) loglanmaz.
            if (response.Status == TransactionStatus.Completed)
                _logger.LogInformation(
                    "İşlem tamamlandı {TransactionNo} {Type} {Amount} {Source} -> {Target}",
                    response.TransactionNo, response.Type, response.Amount,
                    response.SourceAccountNumber, response.TargetAccountNumber);
            else
                _logger.LogWarning(
                    "İşlem başarısız {TransactionNo} {Type} {Amount} {FailureCode}",
                    response.TransactionNo, response.Type, response.Amount, response.FailureCode);

            return new TransactionResult(response, Replayed: false);
        }
        catch (DuplicateKeyException ex) when (ex.ConstraintName == IdempotencyKeyConstraint)
        {
            // 3) Aynı key ile iki istek aynı anda geldi; unique indeks ikinciyi durdurdu. Kazananın sonucunu dön.
            _logger.LogInformation("Eşzamanlı idempotent istek birleştirildi {IdempotencyKey}", key);
            var winner = await _transactions.GetDetailsByIdempotencyKeyAsync(key, cancellationToken)
                         ?? throw new InvalidOperationException("Idempotency kaydı bulunamadı.", ex);
            return Replay(winner, operation);
        }
    }

    private async Task<TransactionResponse> ProcessAsync(Operation operation, string key, CancellationToken cancellationToken)
    {
        var numbers = new[] { operation.SourceAccountNumber, operation.TargetAccountNumber }
            .OfType<string>()
            .ToArray();

        // SELECT ... FOR UPDATE (ID sırasıyla): bu satırlar transaction bitene kadar başka işlemlere kilitli.
        var locked = await _accounts.GetForUpdateAsync(numbers, cancellationToken);

        var source = FindAccount(locked, operation.SourceAccountNumber);
        var target = FindAccount(locked, operation.TargetAccountNumber);
        var now = Now;

        var transaction = operation.Type switch
        {
            TransactionType.Deposit => FinancialTransaction.CreateDeposit(
                target!.Id, operation.Amount, operation.Description, key, now),
            TransactionType.Withdrawal => FinancialTransaction.CreateWithdrawal(
                source!.Id, operation.Amount, operation.Description, key, now),
            _ => FinancialTransaction.CreateTransfer(
                source!.Id, target!.Id, operation.Amount, operation.Description, key, now)
        };

        try
        {
            transaction.Complete(source, target, now);
        }
        catch (DomainException ex)
        {
            // İş kuralı ihlali (yetersiz bakiye, pasif hesap): bakiyeler değişmez, işlem Failed olarak kayda geçer.
            transaction.MarkFailed(ex.Code, ex.Message, now);
        }

        _transactions.Add(transaction);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(transaction, locked);
    }

    private static Account? FindAccount(IReadOnlyList<Account> locked, string? accountNumber)
    {
        if (accountNumber is null)
            return null;

        return locked.FirstOrDefault(a => a.AccountNumber == accountNumber)
               ?? throw new NotFoundException("Hesap", accountNumber);
    }

    private static string ValidateIdempotencyKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > MaxIdempotencyKeyLength)
            throw new ValidationException(new[]
            {
                new ValidationFailure("Idempotency-Key",
                    $"Idempotency-Key header'ı zorunludur ve en fazla {MaxIdempotencyKeyLength} karakter olabilir.")
            });

        return key.Trim();
    }

    /// <summary>Aynı key farklı içerikle kullanıldıysa bu bir istemci hatasıdır; eski sonucu dönmek yanıltıcı olur.</summary>
    private static TransactionResult Replay(TransactionResponse existing, Operation operation)
    {
        var sameRequest = existing.Type == operation.Type
                          && existing.Amount == operation.Amount
                          && existing.SourceAccountNumber == operation.SourceAccountNumber
                          && existing.TargetAccountNumber == operation.TargetAccountNumber;

        if (!sameRequest)
            throw new DomainException("IDEMPOTENCY_KEY_REUSED",
                "Bu Idempotency-Key farklı içerikli bir işlem için zaten kullanıldı.");

        return new TransactionResult(existing, Replayed: true);
    }

    private static TransactionResponse ToResponse(FinancialTransaction t, IReadOnlyList<Account> accounts)
    {
        string? NumberOf(long? id) => id is null ? null : accounts.First(a => a.Id == id).AccountNumber;

        return new TransactionResponse(
            t.TransactionNo, t.Type, t.Status, t.Amount,
            NumberOf(t.SourceAccountId), NumberOf(t.TargetAccountId),
            t.Description, t.FailureCode, t.FailureReason, t.CreatedAt, t.CompletedAt,
            t.Entries.Select(e => new LedgerEntryResponse(
                NumberOf(e.AccountId)!, e.Direction, e.Amount, e.BalanceAfter, e.CreatedAt)).ToList());
    }
}
