namespace FinansProje.Domain.Common;

/// <summary>
/// Entity'lerin değişmez kurallarını (invariant) koruyan küçük yardımcı kontroller.
/// </summary>
internal static class Guard
{
    /// <summary>Kuruş hassasiyeti: kullanıcıdan gelen tutar en fazla 2 ondalık basamak olabilir.</summary>
    private const int MaxAmountScale = 2;

    public static void PositiveAmount(decimal amount)
    {
        if (amount <= 0)
            throw new DomainException(DomainErrors.InvalidAmount, "Tutar sıfırdan büyük olmalıdır.");

        if (decimal.Round(amount, MaxAmountScale) != amount)
            throw new DomainException(DomainErrors.InvalidAmount,
                $"Tutar en fazla {MaxAmountScale} ondalık basamak içerebilir.");
    }

    public static string NotEmpty(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(DomainErrors.RequiredField, $"{fieldName} boş olamaz.");

        return value.Trim();
    }
}
