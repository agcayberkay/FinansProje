using FinansProje.Application.Accounts;
using FinansProje.Application.Common;
using FinansProje.Application.Customers;
using FinansProje.Application.Reports;
using FinansProje.Application.Transactions;
using FinansProje.Infrastructure.Persistence;
using FinansProje.Infrastructure.Persistence.Repositories;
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

        // Scoped: her HTTP isteği kendi DbContext'ini (ve dolayısıyla kendi bağlantı/transaction'ını) kullanır.
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        return services;
    }
}
