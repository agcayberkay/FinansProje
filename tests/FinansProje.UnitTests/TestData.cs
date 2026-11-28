using FinansProje.Domain.Accounts;
using FinansProje.Domain.Common;

namespace FinansProje.UnitTests;

internal static class TestData
{
    public static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Id normalde veritabanı tarafından üretilir (identity). Domain testlerinde DB olmadığı için
    /// yansıma (reflection) ile atanır; ledger kayıtları ve transfer kuralı hesap kimliğine bakar.
    /// </summary>
    public static Account Account(long id, decimal balance = 0m, bool active = true)
    {
        var account = FinansProje.Domain.Accounts.Account.Open(customerId: 1, accountNumber: $"{id:D16}", Now);
        typeof(Entity).GetProperty(nameof(Entity.Id))!.SetValue(account, id);

        if (balance > 0)
            account.Credit(balance, Now);
        if (!active)
            account.Deactivate(Now);

        return account;
    }
}
