using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FinansProje.Api.Auth;

public sealed record LoginRequest(string? Username, string? Password);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, string Username, string Role);

public interface ITokenService
{
    AuthUser? ValidateCredentials(string username, string password);
    LoginResponse CreateToken(AuthUser user);
}

internal sealed class TokenService : ITokenService
{
    private readonly AuthOptions _options;
    private readonly TimeProvider _time;

    public TokenService(IOptions<AuthOptions> options, TimeProvider time)
    {
        _options = options.Value;
        _time = time;
    }

    public AuthUser? ValidateCredentials(string username, string password)
    {
        var user = _options.Users.FirstOrDefault(u =>
            string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));

        // Kullanıcı yoksa da aynı karşılaştırma yapılır: cevap süresinden "kullanıcı var mı" anlaşılmasın.
        var expected = Hash(user?.Password ?? "\0kullanıcı-yok\0");
        var actual = Hash(password);

        // Sabit süreli karşılaştırma (timing attack'e karşı). Hash'ler eşit uzunlukta olduğu için uzunluk da sızmaz.
        return CryptographicOperations.FixedTimeEquals(expected, actual) && user is not null ? user : null;
    }

    public LoginResponse CreateToken(AuthUser user)
    {
        var jwt = _options.Jwt;
        var now = _time.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(jwt.ExpiryMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Username),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("name", user.Username),
            new Claim("role", user.Role)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(jwt.Issuer, jwt.Audience, claims, now, expires, credentials);

        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, user.Username, user.Role);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
