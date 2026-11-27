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
