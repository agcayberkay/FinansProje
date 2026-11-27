using FinansProje.Domain.Accounts;
using FinansProje.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinansProje.Infrastructure.Persistence.Configurations;

internal sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("ledger_entries", t =>
        {
            t.HasCheckConstraint("ck_ledger_entries_amount_positive", "amount > 0");
            t.HasCheckConstraint("ck_ledger_entries_balance_after_non_negative", "balance_after >= 0");
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityAlwaysColumn();

        builder.Property(e => e.Direction).IsRequired();
        builder.Property(e => e.Amount).IsRequired();
        builder.Property(e => e.BalanceAfter).IsRequired();

        // Hesap ekstresi: WHERE account_id = @id ORDER BY created_at.
        builder.HasIndex(e => new { e.AccountId, e.CreatedAt });

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(e => e.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
