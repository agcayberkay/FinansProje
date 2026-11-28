using FinansProje.Application.Accounts;
using FinansProje.Application.Customers;
using FinansProje.Application.Reports;
using FinansProje.Application.Transactions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FinansProje.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddSingleton<IAccountNumberGenerator, RandomAccountNumberGenerator>();

        // Zaman soyutlaması: testlerde sabit bir saat verilebilir.
        services.AddSingleton(TimeProvider.System);

        // Bu assembly'deki tüm AbstractValidator<T> sınıflarını kaydeder.
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        return services;
    }
}
