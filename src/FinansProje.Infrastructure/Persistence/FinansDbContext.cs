using FinansProje.Domain.Accounts;
using FinansProje.Domain.Customers;
using FinansProje.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace FinansProje.Infrastructure.Persistence;

public sealed class FinansDbContext : DbContext
{
    public FinansDbContext(DbContextOptions<FinansDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<FinancialTransaction> Transactions => Set<FinancialTransaction>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Her entity'nin ayarları kendi IEntityTypeConfiguration sınıfında (Configurations klasörü).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinansDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Tüm para alanları tek yerden: numeric(19,4) — hassasiyet kaybı yok.
        configurationBuilder.Properties<decimal>().HavePrecision(19, 4);

        // Enum'lar DB'de okunabilir string olarak tutulur; sıralama değişse de eski veri bozulmaz.
        configurationBuilder.Properties<AccountStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<TransactionType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<TransactionStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<EntryDirection>().HaveConversion<string>().HaveMaxLength(10);
    }
}
