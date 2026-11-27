using FinansProje.Domain.Accounts;
using FinansProje.Domain.Common;

namespace FinansProje.Domain.Transactions;

/// <summary>
/// Bir finansal işlem (yatırma, çekme, transfer).
/// "Transaction" yerine "FinancialTransaction" adı, veritabanı transaction'ı ile karışmasın diye seçildi.
///
/// Kayıt silinmez ve tutarı değişmez; sadece durumu Pending'den Completed veya Failed'a geçer.
/// Bakiye etkisi LedgerEntry kayıtlarıyla (çift taraflı) tutulur.
/// </summary>
public sealed class FinancialTransaction : Entity
{
    private readonly List<LedgerEntry> _entries = new();

    public Guid TransactionNo { get; private set; }
    public TransactionType Type { get; private set; }
    public TransactionStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public long? SourceAccountId { get; private set; }
    public long? TargetAccountId { get; private set; }
    public string? Description { get; private set; }

    /// <summary>Makine tarafından okunabilir başarısızlık kodu (ör. INSUFFICIENT_BALANCE); raporlarda gruplanır.</summary>
    public string? FailureCode { get; private set; }

    public string? FailureReason { get; private set; }

    /// <summary>İstemcinin gönderdiği Idempotency-Key; aynı istek tekrar gelirse yeni işlem açılmaz.</summary>
    public string? IdempotencyKey { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public IReadOnlyCollection<LedgerEntry> Entries => _entries.AsReadOnly();

    // EF Core materialization için.
    private FinancialTransaction() { }

    private FinancialTransaction(
        TransactionType type, decimal amount, long? sourceAccountId, long? targetAccountId,
        string? description, string? idempotencyKey, DateTime now)
    {
        Guard.PositiveAmount(amount);

        TransactionNo = Guid.NewGuid();
        Type = type;
        Status = TransactionStatus.Pending;
        Amount = amount;
        SourceAccountId = sourceAccountId;
        TargetAccountId = targetAccountId;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IdempotencyKey = idempotencyKey;
        CreatedAt = now;
    }

    public static FinancialTransaction CreateDeposit(
        long accountId, decimal amount, string? description, string? idempotencyKey, DateTime now)
        => new(TransactionType.Deposit, amount, null, accountId, description, idempotencyKey, now);

    public static FinancialTransaction CreateWithdrawal(
        long accountId, decimal amount, string? description, string? idempotencyKey, DateTime now)
        => new(TransactionType.Withdrawal, amount, accountId, null, description, idempotencyKey, now);

    public static FinancialTransaction CreateTransfer(
        long sourceAccountId, long targetAccountId, decimal amount,
        string? description, string? idempotencyKey, DateTime now)
    {
        if (sourceAccountId == targetAccountId)
            throw new DomainException(DomainErrors.SameAccountTransfer, "Bir hesaptan aynı hesaba transfer yapılamaz.");

        return new(TransactionType.Transfer, amount, sourceAccountId, targetAccountId, description, idempotencyKey, now);
    }

    /// <summary>
    /// İşlemi hesaplara uygular, ledger kayıtlarını oluşturur ve Completed yapar.
    /// Çağıran taraf, hesapları kilitlenmiş (SELECT ... FOR UPDATE) olarak vermekle sorumludur.
    /// Bakiye yetersizse DomainException fırlar; işlem Pending kalır, çağıran MarkFailed ile kapatır.
    /// </summary>
    public void Complete(Account? source, Account? target, DateTime now)
    {
        EnsurePending();

        // Önce iki taraf da doğrulanır, sonra uygulanır. Böylece kaynak hesap borçlandırıldıktan sonra
        // hedef hesabın pasif olduğu anlaşılırsa bellekte "yarım" bir işlem kalmaz.
        source?.EnsureCanDebit(Amount);
        target?.EnsureCanCredit(Amount);

        if (source is not null)
        {
            source.Debit(Amount, now);
            _entries.Add(new LedgerEntry(source.Id, EntryDirection.Debit, Amount, source.Balance, now));
        }

        if (target is not null)
        {
            target.Credit(Amount, now);
            _entries.Add(new LedgerEntry(target.Id, EntryDirection.Credit, Amount, target.Balance, now));
        }

        Status = TransactionStatus.Completed;
        CompletedAt = now;
    }

    public void MarkFailed(string code, string reason, DateTime now)
    {
        EnsurePending();

        Status = TransactionStatus.Failed;
        FailureCode = code;
        FailureReason = reason;
        CompletedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != TransactionStatus.Pending)
            throw new DomainException(DomainErrors.InvalidStatusTransition,
                $"{Status} durumundaki işlemin durumu değiştirilemez.");
    }
}
