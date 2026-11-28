using System.Diagnostics;
using System.Reflection;
using System.Text.Json.Serialization;
using FinansProje.Api.Auth;
using FinansProje.Api.ExceptionHandling;
using FinansProje.Application;
using FinansProje.Infrastructure;
using FinansProje.Infrastructure.Persistence;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Yapılandırılmış loglama: seviyeler ve çıktı appsettings'teki "Serilog" bölümünden.
builder.Host.UseSerilog((context, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext());

// Connection string şifre içerdiği için appsettings'te değil:
// lokalde user-secrets, Docker'da ConnectionStrings__Default ortam değişkeni.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("'ConnectionStrings:Default' ayarı bulunamadı.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddApiSecurity(builder.Configuration);

// Tüm hata yanıtları ProblemDetails; her birine izleme için traceId eklenir (loglarla eşleştirmek için).
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHealthChecks().AddDbContextCheck<FinansDbContext>("database");

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        // Enum'lar JSON'da da sayı değil okunabilir metin: "Active", "Completed".
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Tutar "1250.50" gibi string olarak da gönderilebilir: JS number (double) hassasiyet kaybını önler.
        o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FinansProje API",
        Version = "v1",
        Description = "Finansal işlem ve para transferi sistemi. Önce /api/auth/login ile token alın, " +
                      "sonra sağ üstteki Authorize butonuna 'Bearer {token}' değil sadece token'ı girin."
    });

    // Controller'lardaki XML yorumları Swagger dokümanına eklenir (API dokümantasyonu).
    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    options.IncludeXmlComments(xml);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "POST /api/auth/login ile alınan accessToken"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
    });
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    await app.Services.MigrateDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages(); // gövdesiz 401/403/404 yanıtları da ProblemDetails olur

// Temel güvenlik header'ları.
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});

// Her istek tek satır log: metot, yol, durum kodu, süre (+ kullanıcı).
app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = (diagnostics, http) =>
    diagnostics.Set("User", http.User.Identity?.Name ?? "anonim"));

if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (app.Configuration.GetValue("Https:Redirect", true))
    app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

// Integration testlerde WebApplicationFactory<Program> için.
public partial class Program;
