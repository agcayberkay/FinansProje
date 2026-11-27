using FinansProje.Domain.Transactions;

namespace FinansProje.Application.Transactions;

/// <summary>Para yatırma ve çekme isteği (tek hesaplı işlemler).</summary>
public sealed record AccountOperationRequest(string AccountNumber, decimal Amount, string? Description);

public sealed record TransferRequest(
    string SourceAccountNumber, string TargetAccountNumber, decimal Amount, string? Description);

public sealed record LedgerEntryResponse(
    string AccountNumber, EntryDirection Direction, decimal Amount, decimal BalanceAfter, DateTime CreatedAt);

public sealed record TransactionResponse(
    Guid TransactionNo,
    TransactionType Type,
    TransactionStatus Status,
    decimal Amount,
    string? SourceAccountNumber,
    string? TargetAccountNumber,
    string? Description,
    string? FailureCode,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    IReadOnlyList<LedgerEntryResponse> Entries);

/// <param name="Replayed">Aynı Idempotency-Key ile tekrar gelindi; yeni işlem açılmadı, ilk sonuç döndü.</param>
public sealed record TransactionResult(TransactionResponse Transaction, bool Replayed);
