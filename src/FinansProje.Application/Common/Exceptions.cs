namespace FinansProje.Application.Common;

/// <summary>İstenen kayıt yok → 404.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string resource, object key)
        : base($"{resource} bulunamadı: {key}") { }
}

/// <summary>Kayıt mevcut durumla çakışıyor (ör. aynı TCKN) → 409.</summary>
public sealed class ConflictException : Exception
{
    public string Code { get; }

    public ConflictException(string code, string message) : base(message)
    {
        Code = code;
    }
}

/// <summary>
/// Kilit beklerken zaman aşımı (lock_timeout) veya deadlock → 409, istemci tekrar deneyebilir.
/// Kilitler ID sırasıyla alındığı için deadlock beklenmez; yine de kullanıcıya 500 gösterilmez.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(Exception innerException)
        : base("Hesap şu anda başka bir işlemde kullanılıyor, lütfen tekrar deneyin.", innerException) { }
}

/// <summary>
/// DB'deki unique kısıtı ihlal edildi → 409. Infrastructure, Npgsql hatasını buna çevirir;
/// böylece Application katmanı veritabanı sağlayıcısını bilmez.
/// Ön kontrolden ("var mı?") sonra aynı anda gelen iki istekte bile veri tekilliği DB tarafından korunur.
/// </summary>
public sealed class DuplicateKeyException : Exception
{
    public string? ConstraintName { get; }

    public DuplicateKeyException(string? constraintName, Exception innerException)
        : base("Kayıt zaten mevcut.", innerException)
    {
        ConstraintName = constraintName;
    }
}
