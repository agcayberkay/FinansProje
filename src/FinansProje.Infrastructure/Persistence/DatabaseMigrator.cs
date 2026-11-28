using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinansProje.Infrastructure.Persistence;

public static class DatabaseMigrator
{
    /// <summary>
    /// Bekleyen migration'ları uygular (Docker'da Database__MigrateOnStartup=true ile).
    /// DB container'ı healthy olsa bile ilk bağlantı gecikebilir; kısa aralıklarla birkaç kez denenir.
    /// Not: Çok instance'lı production'da migration ayrı bir adımda (CI/CD) çalıştırılmalıdır.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, int maxAttempts = 10)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinansDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseMigrator");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync();
                logger.LogInformation("Veritabanı migration'ları uygulandı");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(ex, "Migration denemesi {Attempt}/{Max} başarısız, tekrar denenecek", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}
