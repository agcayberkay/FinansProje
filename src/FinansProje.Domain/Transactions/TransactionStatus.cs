namespace FinansProje.Domain.Transactions;

/// <summary>
/// Geçerli geçişler: Pending → Completed, Pending → Failed. Completed ve Failed son durumlardır.
/// </summary>
public enum TransactionStatus
{
    Pending,
    Completed,
    Failed
}
