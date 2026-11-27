using FinansProje.Domain.Accounts;
using FinansProje.Domain.Common;

namespace FinansProje.Domain.Customers;

/// <summary>
/// Müşteri. Finansal kayıtlarla ilişkili olduğu için silinmez, sadece pasife alınır.
/// </summary>
public sealed class Customer : Entity
{
    private readonly List<Account> _accounts = new();

    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string NationalId { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Phone { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<Account> Accounts => _accounts.AsReadOnly();

    // EF Core materialization için.
    private Customer() { }

    public static Customer Create(
        string firstName, string lastName, string nationalId, string email, string? phone, DateTime now)
    {
        var customer = new Customer
        {
            NationalId = Guard.NotEmpty(nationalId, nameof(NationalId)),
            IsActive = true,
            CreatedAt = now
        };
        customer.SetDetails(firstName, lastName, email, phone);
        return customer;
    }

    /// <summary>TCKN değişmez; sadece iletişim ve ad bilgileri güncellenebilir.</summary>
    public void Update(string firstName, string lastName, string email, string? phone, DateTime now)
    {
        SetDetails(firstName, lastName, email, phone);
        UpdatedAt = now;
    }

    /// <summary>Hesap sadece aktif müşteriye açılabilir; kural müşterinin kendisinde durur.</summary>
    public Account OpenAccount(string accountNumber, DateTime now)
    {
        if (!IsActive)
            throw new DomainException(DomainErrors.CustomerNotActive, "Pasif müşteriye hesap açılamaz.");

        var account = Account.Open(Id, accountNumber, now);
        _accounts.Add(account);
        return account;
    }

    public void Activate(DateTime now)
    {
        IsActive = true;
        UpdatedAt = now;
    }

    public void Deactivate(DateTime now)
    {
        IsActive = false;
        UpdatedAt = now;
    }

    private void SetDetails(string firstName, string lastName, string email, string? phone)
    {
        FirstName = Guard.NotEmpty(firstName, nameof(FirstName));
        LastName = Guard.NotEmpty(lastName, nameof(LastName));
        // E-posta karşılaştırması büyük/küçük harfe duyarsız olsun diye normalize edilir (unique indeks için önemli).
        Email = Guard.NotEmpty(email, nameof(Email)).ToLowerInvariant();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
    }
}
