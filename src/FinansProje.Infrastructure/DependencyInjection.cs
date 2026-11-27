using FinansProje.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinansProje.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Infrastructure katmanının servis kayıtları. Api (composition root) sadece bu metodu çağırır;
    /// EF Core / Npgsql detayları Api'ye sızmaz.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FinansDbContext>(options =>
            options.UseNpgsql(connectionString)
                   .UseSnakeCaseNamingConvention());

        return services;
    }
}
