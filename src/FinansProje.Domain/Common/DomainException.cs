namespace FinansProje.Domain.Common;

/// <summary>
/// Bir iş kuralı ihlal edildiğinde fırlatılır.
/// Code alanı API katmanında anlamlı hata yanıtına (ProblemDetails) çevrilecek.
/// </summary>
public sealed class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}
