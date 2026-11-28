using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace FinansProje.IntegrationTests.Infrastructure;

/// <summary>
/// Gerçek uygulamayı (tüm middleware, auth, EF Core) bellekte ayağa kaldırır; veritabanı olarak
/// Testcontainers ile Docker'da geçici bir PostgreSQL 16 başlatır. In-memory DB yerine gerçek Postgres:
/// satır kilitleri (FOR UPDATE), CHECK kısıtları, unique indeksler ve ham SQL raporları gerçekten test edilir.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminUser = "admin";
    public const string AdminPassword = "Test.Admin.123";
    public const string ViewerUser = "viewer";
    public const string ViewerPassword = "Test.Viewer.123";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" ortamı: user-secrets yüklenmez, tüm ayarlar aşağıdan gelir.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Https:Redirect", "false");
        builder.UseSetting("RateLimiting:LoginPermitLimit", "1000");
        builder.UseSetting("Auth:Jwt:Key", "integration-test-signing-key-at-least-32-chars!");
        builder.UseSetting("Auth:Users:0:Username", AdminUser);
        builder.UseSetting("Auth:Users:0:Password", AdminPassword);
        builder.UseSetting("Auth:Users:0:Role", "Admin");
        builder.UseSetting("Auth:Users:1:Username", ViewerUser);
        builder.UseSetting("Auth:Users:1:Password", ViewerPassword);
        builder.UseSetting("Auth:Users:1:Role", "Viewer");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
    }

    public Task InitializeAsync() => _postgres.StartAsync();

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public Task<HttpClient> CreateAdminClientAsync() => CreateClientAsync(AdminUser, AdminPassword);

    public Task<HttpClient> CreateViewerClientAsync() => CreateClientAsync(ViewerUser, ViewerPassword);

    private async Task<HttpClient> CreateClientAsync(string username, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<LoginDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    private sealed record LoginDto(string AccessToken);
}

/// <summary>Tüm test sınıfları tek container'ı paylaşır (her sınıf için yeni Postgres başlatmak yavaş olur).</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
