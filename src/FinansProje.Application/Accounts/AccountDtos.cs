using FinansProje.Domain.Accounts;

namespace FinansProje.Application.Accounts;

public sealed record AccountResponse(
    string AccountNumber,
    long CustomerId,
    string Currency,
    decimal Balance,
    AccountStatus Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static AccountResponse From(Account a) => new(
        a.AccountNumber, a.CustomerId, a.Currency, a.Balance, a.Status, a.CreatedAt, a.UpdatedAt);
}
