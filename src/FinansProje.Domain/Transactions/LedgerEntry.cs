using FinansProje.Domain.Common;

namespace FinansProje.Domain.Transactions;

/// <summary>
/// Bir hesabın bakiyesindeki tek bir hareket. Oluşturulduktan sonra değişmez (append-only);
/// bu yüzden hiçbir property'nin set eden bir metodu yoktur.
/// </summary>
public sealed class LedgerEntry : Entity
{
    public long TransactionId { get; private set; }
    public long AccountId { get; private set; }
    public EntryDirection Direction { get; private set; }
    public decimal Amount { get; private set; }

    /// <summary>Hareket sonrası bakiye: geçmişe dönük ekstre için tekrar hesaplama gerektirmez.</summary>
    public decimal BalanceAfter { get; private set; }

    public DateTime CreatedAt { get; private set; }

    // EF Core materialization için.
    private LedgerEntry() { }

    internal LedgerEntry(long accountId, EntryDirection direction, decimal amount, decimal balanceAfter, DateTime now)
    {
        AccountId = accountId;
        Direction = direction;
        Amount = amount;
        BalanceAfter = balanceAfter;
        CreatedAt = now;
    }
}
