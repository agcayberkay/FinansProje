using FinansProje.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinansProje.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts", t =>
        {
            // Son savunma hattı: kodda bir hata olsa bile bakiye eksiye düşemez.
            t.HasCheckConstraint("ck_accounts_balance_non_negative", "balance >= 0");
        });

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).UseIdentityAlwaysColumn();

        builder.Property(a => a.AccountNumber).HasMaxLength(26).IsRequired();
        builder.Property(a => a.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        builder.Property(a => a.Balance).IsRequired();
        builder.Property(a => a.Status).IsRequired();

        // Hesaplanan property; DB'de kolonu yok.
        builder.Ignore(a => a.IsActive);

        builder.HasIndex(a => a.AccountNumber).IsUnique();
        // customer_id indeksi FK için EF tarafından otomatik açılır (Postgres FK'ye kendiliğinden indeks açmaz).
    }
}
