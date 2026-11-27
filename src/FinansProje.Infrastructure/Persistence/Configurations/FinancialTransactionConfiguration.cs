using FinansProje.Domain.Accounts;
using FinansProje.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinansProje.Infrastructure.Persistence.Configurations;

internal sealed class FinancialTransactionConfiguration : IEntityTypeConfiguration<FinancialTransaction>
{
    public void Configure(EntityTypeBuilder<FinancialTransaction> builder)
    {
        builder.ToTable("transactions", t =>
        {
            t.HasCheckConstraint("ck_transactions_amount_positive", "amount > 0");

            // İşlem türü ile hesap kolonları tutarlı olmalı; kod hata yapsa bile DB tutarsız satırı kabul etmez.
            t.HasCheckConstraint("ck_transactions_type_accounts",
                """
                (type = 'Deposit'    AND source_account_id IS NULL     AND target_account_id IS NOT NULL) OR
                (type = 'Withdrawal' AND source_account_id IS NOT NULL AND target_account_id IS NULL) OR
                (type = 'Transfer'   AND source_account_id IS NOT NULL AND target_account_id IS NOT NULL
                                     AND source_account_id <> target_account_id)
                """);

            // Pending işlemin bitiş zamanı olmaz; Completed/Failed işlemin mutlaka olur.
            t.HasCheckConstraint("ck_transactions_completed_at",
                "(status = 'Pending') = (completed_at IS NULL)");
        });

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).UseIdentityAlwaysColumn();

        builder.Property(t => t.TransactionNo).IsRequired();
        builder.Property(t => t.Type).IsRequired();
        builder.Property(t => t.Status).IsRequired();
        builder.Property(t => t.Amount).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(500);
        builder.Property(t => t.FailureCode).HasMaxLength(50);
        builder.Property(t => t.FailureReason).HasMaxLength(500);
        builder.Property(t => t.IdempotencyKey).HasMaxLength(100);

        builder.HasIndex(t => t.TransactionNo).IsUnique();

        // Aynı Idempotency-Key ile ikinci bir işlem DB seviyesinde de açılamaz.
        builder.HasIndex(t => t.IdempotencyKey)
            .IsUnique()
            .HasFilter("idempotency_key IS NOT NULL");

        // Hesap bazlı işlem geçmişi: WHERE source = @id OR target = @id ORDER BY created_at.
        // İki ayrı bileşik indeks; Postgres bunları BitmapOr ile birleştirebilir.
        // (Bu indeksler FK kolonuyla başladığı için EF ayrıca tek kolonlu FK indeksi açmaz.)
        builder.HasIndex(t => new { t.SourceAccountId, t.CreatedAt });
        builder.HasIndex(t => new { t.TargetAccountId, t.CreatedAt });

        // Günlük / haftalık / aylık raporlar tarih aralığıyla tarar.
        builder.HasIndex(t => t.CreatedAt);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => t.SourceAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => t.TargetAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(t => t.Entries)
            .WithOne()
            .HasForeignKey(e => e.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
