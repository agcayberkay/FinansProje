using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace FinansProje.Api.Auth;

public static class RateLimitPolicies
{
    public const string Login = "login";
}

public static class SecurityExtensions
{
    /// <summary>JWT doğrulama, varsayılan olarak "giriş yapmış olmak zorunlu" politikası ve rate limiting.</summary>
    public static IServiceCollection AddApiSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(AuthOptions.SectionName);
        var auth = section.Get<AuthOptions>() ?? new AuthOptions();
        auth.Validate();

        services.Configure<AuthOptions>(section);
        services.AddSingleton<ITokenService, TokenService>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false; // "role"/"name" claim'leri olduğu gibi kalsın
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = auth.Jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = auth.Jwt.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(auth.Jwt.Key)),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });

        // Varsayılan: her endpoint giriş ister. Açık olanlar [AllowAnonymous] ile işaretlenir (login, health).
        // Yazma işlemleri ayrıca [Authorize(Roles = Roles.Admin)] ister.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        var loginPermitLimit = configuration.GetValue("RateLimiting:LoginPermitLimit", 5);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Kaba kuvvet (brute force) koruması: IP başına dakikada sınırlı giriş denemesi.
            options.AddPolicy(RateLimitPolicies.Login, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = loginPermitLimit,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>()
                    .WriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = context.HttpContext,
                        ProblemDetails = new ProblemDetails
                        {
                            Status = StatusCodes.Status429TooManyRequests,
                            Title = "Çok fazla istek",
                            Detail = "Çok fazla deneme yapıldı, lütfen bir dakika sonra tekrar deneyin.",
                            Extensions = { ["code"] = "RATE_LIMITED" }
                        }
                    });
            };
        });

        return services;
    }
}
