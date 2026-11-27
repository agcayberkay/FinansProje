using FluentValidation;

namespace FinansProje.Application.Transactions;

internal static class TransactionRules
{
    /// <summary>İşlem başına iş limiti.</summary>
    public const decimal MaxAmount = 1_000_000m;

    public static IRuleBuilderOptions<T, decimal> ValidAmount<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThan(0).WithMessage("Tutar sıfırdan büyük olmalıdır.")
            .LessThanOrEqualTo(MaxAmount).WithMessage($"İşlem başına en fazla {MaxAmount:N0} TL işlem yapılabilir.")
            .PrecisionScale(19, 2, ignoreTrailingZeros: true).WithMessage("Tutar en fazla 2 ondalık basamak içerebilir.");
}

public sealed class AccountOperationRequestValidator : AbstractValidator<AccountOperationRequest>
{
    public AccountOperationRequestValidator()
    {
        RuleFor(x => x.AccountNumber).NotEmpty();
        RuleFor(x => x.Amount).ValidAmount();
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(x => x.SourceAccountNumber).NotEmpty();
        RuleFor(x => x.TargetAccountNumber).NotEmpty()
            .NotEqual(x => x.SourceAccountNumber).WithMessage("Bir hesaptan aynı hesaba transfer yapılamaz.");
        RuleFor(x => x.Amount).ValidAmount();
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
