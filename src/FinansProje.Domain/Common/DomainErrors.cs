namespace FinansProje.Domain.Common;

/// <summary>
/// Hata kodları tek yerde toplanır; böylece istemci (ve testler) metne değil koda göre karar verir.
/// </summary>
public static class DomainErrors
{
    public const string InvalidAmount = "INVALID_AMOUNT";
    public const string InsufficientBalance = "INSUFFICIENT_BALANCE";
    public const string AccountNotActive = "ACCOUNT_NOT_ACTIVE";
    public const string CustomerNotActive = "CUSTOMER_NOT_ACTIVE";
    public const string SameAccountTransfer = "SAME_ACCOUNT_TRANSFER";
    public const string InvalidStatusTransition = "INVALID_STATUS_TRANSITION";
    public const string RequiredField = "REQUIRED_FIELD";
}
