using FluentValidation;

namespace FinansProje.Application.Common;

/// <summary>
/// Müşteri ve hesap için aktif/pasif isteği. bool? kullanıldı: alan gönderilmezse
/// varsayılan false ile kaydı yanlışlıkla pasife almak yerine 400 dönülür.
/// </summary>
public sealed record UpdateStatusRequest(bool? IsActive);

public sealed class UpdateStatusRequestValidator : AbstractValidator<UpdateStatusRequest>
{
    public UpdateStatusRequestValidator()
    {
        RuleFor(x => x.IsActive).NotNull().WithMessage("isActive alanı zorunludur.");
    }
}
