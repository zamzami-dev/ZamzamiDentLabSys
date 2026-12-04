using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CashTransactionConfiguration : IEntityTypeConfiguration<CashTransaction>
    {
        public void Configure(EntityTypeBuilder<CashTransaction> builder)
        {
            builder.ToTable("CashTransactions");
            builder.HasKey(e => e.CashTransactionID);
            builder.Property(e => e.Direction).HasMaxLength(10).HasConversion<string>();
            builder.Property(e => e.Category).HasMaxLength(30).HasConversion<string>();
            builder.Property(e => e.PartyType).HasMaxLength(20).HasConversion<string>();
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.Property(e => e.PartyName).HasMaxLength(150);
            builder.Property(e => e.Reference).HasMaxLength(100);
            builder.Property(e => e.Description).HasMaxLength(500);
            builder.Property(e => e.SourceType).HasMaxLength(30);

            builder.HasIndex(e => new { e.LabID, e.TransactionDate });
            builder.HasIndex(e => new { e.CashAccountID, e.TransactionDate });
            builder.HasIndex(e => new { e.SourceType, e.SourceID });

            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.CashAccount).WithMany(a => a.Transactions)
                .HasForeignKey(e => e.CashAccountID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.CreatedByUser).WithMany()
                .HasForeignKey(e => e.CreatedByUserID).OnDelete(DeleteBehavior.SetNull);
        }
    }
}
