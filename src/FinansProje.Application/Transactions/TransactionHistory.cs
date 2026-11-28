using FinansProje.Domain.Transactions;
using FluentValidation;

namespace FinansProje.Application.Transactions;

/// <summary>
/// İşlem geçmişi sorgu parametreleri (query string). Tarihler offset'li ISO-8601 olarak gelir
/// (ör. 2026-11-28T00:00:00+03:00) ve UTC'ye çevrilerek sorgulanır. Tarih aralığı iki uçta da dahildir.
/// </summary>
public sealed record TransactionHistoryRequest
{
    public string? AccountNumber { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public TransactionType? Type { get; init; }
    public TransactionStatus? Status { get; init; }
    public decimal? MinAmount { get; init; }
    public decimal? MaxAmount { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }

    /// <summary>createdAt (varsayılan) veya amount.</summary>
    public string? SortBy { get; init; }

    /// <summary>desc (varsayılan) veya asc.</summary>
    public string? SortDirection { get; init; }
}

public enum TransactionSortField
{
    CreatedAt,
    Amount
}

/// <summary>Repository'ye giden, doğrulanmış ve normalize edilmiş filtre.</summary>
public sealed record TransactionFilter(
    long? AccountId,
    DateTime? FromUtc,
    DateTime? ToUtc,
    TransactionType? Type,
    TransactionStatus? Status,
    decimal? MinAmount,
    decimal? MaxAmount,
    TransactionSortField SortBy,
    bool Descending);

/// <summary>Liste satırı: ledger kayıtları olmadan (detay ayrı endpoint'te).</summary>
public sealed record TransactionListItem(
    Guid TransactionNo,
    TransactionType Type,
    TransactionStatus Status,
    decimal Amount,
    string? SourceAccountNumber,
    string? TargetAccountNumber,
    string? Description,
    string? FailureCode,
    DateTime CreatedAt,
    DateTime? CompletedAt);

public sealed class TransactionHistoryRequestValidator : AbstractValidator<TransactionHistoryRequest>
{
    private static readonly string[] SortFields = ["createdAt", "amount"];
    private static readonly string[] SortDirections = ["asc", "desc"];

    public TransactionHistoryRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.MinAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxAmount).GreaterThanOrEqualTo(0);

        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || x.From <= x.To)
            .WithName("To").WithMessage("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        RuleFor(x => x)
            .Must(x => x.MinAmount is null || x.MaxAmount is null || x.MinAmount <= x.MaxAmount)
            .WithName("MaxAmount").WithMessage("En fazla tutar en az tutardan küçük olamaz.");

        // Sıralama alanı beyaz listeyle sınırlı: kullanıcı girdisi asla doğrudan ORDER BY'a gitmez.
        RuleFor(x => x.SortBy)
            .Must(v => v is null || SortFields.Contains(v, StringComparer.OrdinalIgnoreCase))
            .WithMessage("sortBy sadece 'createdAt' veya 'amount' olabilir.");
        RuleFor(x => x.SortDirection)
            .Must(v => v is null || SortDirections.Contains(v, StringComparer.OrdinalIgnoreCase))
            .WithMessage("sortDirection sadece 'asc' veya 'desc' olabilir.");
    }
}
