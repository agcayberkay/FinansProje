using FinansProje.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinansProje.Api.Controllers;

/// <summary>Kimlik doğrulama: kullanıcı adı/şifre ile JWT alınır, sonraki isteklerde "Authorization: Bearer" gönderilir.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthController> _logger;

    public AuthController(ITokenService tokens, ILogger<AuthController> logger)
    {
        _tokens = tokens;
        _logger = logger;
    }

    /// <summary>Giriş yapar ve erişim token'ı döner. Kaba kuvvete karşı IP başına dakikada sınırlı deneme.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public IActionResult Login(LoginRequest request)
    {
        var user = _tokens.ValidateCredentials(request.Username ?? "", request.Password ?? "");

        if (user is null)
        {
            // Şifre asla loglanmaz. Hangi bilginin yanlış olduğu da söylenmez (kullanıcı adı tahminini zorlaştırır).
            _logger.LogWarning("Başarısız giriş denemesi: {Username}", request.Username);
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Giriş başarısız",
                detail: "Kullanıcı adı veya şifre hatalı.");
        }

        _logger.LogInformation("Kullanıcı giriş yaptı: {Username} ({Role})", user.Username, user.Role);
        return Ok(_tokens.CreateToken(user));
    }

    /// <summary>Token'daki kullanıcı bilgisi.</summary>
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Me() => Ok(new
    {
        Username = User.Identity?.Name,
        Role = User.FindFirst("role")?.Value
    });
}
