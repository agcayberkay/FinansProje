namespace FinansProje.Api.Auth;

/// <summary>
/// "Auth" ayar bölümü. Anahtar ve şifreler repoda değil: lokalde user-secrets, Docker'da ortam değişkeni.
/// </summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public JwtOptions Jwt { get; init; } = new();

    /// <summary>
    /// Demo kapsamı: kullanıcılar ayardan gelir. Gerçek sistemde kullanıcı tablosu + PBKDF2/Argon2 hash
    /// (ASP.NET Core Identity) veya harici kimlik sağlayıcı (Keycloak, Entra ID) kullanılır.
    /// </summary>
    public List<AuthUser> Users { get; init; } = [];

    /// <summary>Yanlış ayarla açılmak yerine uygulama başlarken açık hatayla durur (fail fast).</summary>
    public void Validate()
    {
        if (Jwt.Key.Length < 32)
            throw new InvalidOperationException("Auth:Jwt:Key en az 32 karakter olmalıdır.");
        if (Users.Count == 0 || Users.Any(u => string.IsNullOrWhiteSpace(u.Username) || string.IsNullOrEmpty(u.Password)))
            throw new InvalidOperationException("Auth:Users en az bir geçerli kullanıcı içermelidir.");
        if (Users.Any(u => u.Role is not (Roles.Admin or Roles.Viewer)))
            throw new InvalidOperationException("Kullanıcı rolü 'Admin' veya 'Viewer' olmalıdır.");
    }
}

public sealed class JwtOptions
{
    public string Issuer { get; init; } = "FinansProje";
    public string Audience { get; init; } = "FinansProje.Panel";
    public string Key { get; init; } = "";
    public int ExpiryMinutes { get; init; } = 60;
}

public sealed class AuthUser
{
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";
    public string Role { get; init; } = Roles.Viewer;
}

/// <summary>Admin: tüm işlemler. Viewer: sadece okuma (listeleme, detay, geçmiş, raporlar).</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Viewer = "Viewer";
}
