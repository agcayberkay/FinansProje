using FinansProje.Domain.Common;

namespace FinansProje.Domain.Accounts;

/// <summary>
/// Bakiye tutan hesap. Bakiye sadece Credit/Debit metotlarıyla değişir;
/// dışarıdan doğrudan atanamaz (private set).
/// </summary>
public sealed class Account : Entity
{
    public const string DefaultCurrency = "TRY";

    public long CustomerId { get; private set; }
    public string AccountNumber { get; private set; } = null!;
    public string Currency { get; private set; } = null!;
    public decimal Balance { get; private set; }
    public AccountStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public bool IsActive => Status == AccountStatus.Active;

    // EF Core materialization için.
    private Account() { }

    public static Account Open(long customerId, string accountNumber, DateTime now) => new()
    {
        CustomerId = customerId,
        AccountNumber = Guard.NotEmpty(accountNumber, nameof(AccountNumber)),
        Currency = DefaultCurrency,
        Balance = 0m,
        Status = AccountStatus.Active,
        CreatedAt = now
    };

    public void Activate(DateTime now)
    {
        Status = AccountStatus.Active;
        UpdatedAt = now;
    }

    public void Deactivate(DateTime now)
    {
        Status = AccountStatus.Passive;
        UpdatedAt = now;
    }

    /// <summary>Hesaba para girişi (yatırma veya gelen transfer).</summary>
    public void Credit(decimal amount, DateTime now)
    {
        EnsureCanCredit(amount);

        Balance += amount;
        UpdatedAt = now;
    }

    /// <summary>Hesaptan para çıkışı (çekme veya giden transfer).</summary>
    public void Debit(decimal amount, DateTime now)
    {
        EnsureCanDebit(amount);

        Balance -= amount;
        UpdatedAt = now;
    }

    /// <summary>Durumu değiştirmeden kontrol eder; transferde iki taraf da önce doğrulanır.</summary>
    public void EnsureCanCredit(decimal amount)
    {
        EnsureActive();
        Guard.PositiveAmount(amount);
    }

    /// <summary>Durumu değiştirmeden kontrol eder; transferde iki taraf da önce doğrulanır.</summary>
    public void EnsureCanDebit(decimal amount)
    {
        EnsureActive();
        Guard.PositiveAmount(amount);

        if (Balance < amount)
            throw new DomainException(DomainErrors.InsufficientBalance, "Hesap bakiyesi yetersiz.");
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new DomainException(DomainErrors.AccountNotActive, $"{AccountNumber} numaralı hesap aktif değil.");
    }
}
