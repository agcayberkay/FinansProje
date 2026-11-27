using FluentValidation;

namespace FinansProje.Application.Customers;

public sealed class CreateCustomerRequestValidator : AbstractValidator<CreateCustomerRequest>
{
    public CreateCustomerRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NationalId)
            .NotEmpty()
            .Must(NationalIdValidator.IsValid).WithMessage("Geçerli bir TC kimlik numarası giriniz.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Phone).Matches(CustomerRules.PhonePattern).When(x => !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("Telefon numarası 10-15 haneli olmalıdır.");
    }
}

public sealed class UpdateCustomerRequestValidator : AbstractValidator<UpdateCustomerRequest>
{
    public UpdateCustomerRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Phone).Matches(CustomerRules.PhonePattern).When(x => !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("Telefon numarası 10-15 haneli olmalıdır.");
    }
}

internal static class CustomerRules
{
    /// <summary>İsteğe bağlı "+" ve 10-15 rakam.</summary>
    public const string PhonePattern = @"^\+?[0-9]{10,15}$";
}

/// <summary>
/// TC kimlik numarası algoritması:
/// 11 hane, ilk hane 0 olamaz;
/// 10. hane = ((tek sıradakiler toplamı * 7) - çift sıradakiler toplamı) mod 10;
/// 11. hane = ilk 10 hanenin toplamı mod 10.
/// </summary>
public static class NationalIdValidator
{
    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != 11 || !value.All(char.IsAsciiDigit) || value[0] == '0')
            return false;

        var d = value.Select(c => c - '0').ToArray();

        var oddSum = d[0] + d[2] + d[4] + d[6] + d[8];
        var evenSum = d[1] + d[3] + d[5] + d[7];

        var tenth = ((oddSum * 7 - evenSum) % 10 + 10) % 10; // negatif mod'a karşı
        var eleventh = d.Take(10).Sum() % 10;

        return d[9] == tenth && d[10] == eleventh;
    }
}
