namespace FinansProje.Domain.Transactions;

/// <summary>
/// Çift taraflı kayıt (double-entry) yönü: Debit hesaptan çıkış, Credit hesaba giriş.
/// </summary>
public enum EntryDirection
{
    Debit,
    Credit
}
