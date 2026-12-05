using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
    {
        public void Configure(EntityTypeBuilder<Voucher> builder)
        {
            builder.ToTable("Vouchers");
            builder.HasKey(e => e.VoucherID);
            builder.Property(e => e.VoucherNumber).HasMaxLength(30);
            builder.Property(e => e.Type).HasMaxLength(20);
            builder.Property(e => e.PartyType).HasMaxLength(20);
            builder.Property(e => e.PartyName).HasMaxLength(200);
            builder.Property(e => e.Reference).HasMaxLength(100);
            builder.Property(e => e.Description).HasMaxLength(500);
            builder.Property(e => e.Notes).HasMaxLength(500);
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.Property(e => e.VoucherDate).HasColumnType("datetime2");
            builder.Property(e => e.Status).HasMaxLength(20).HasConversion<string>();
            builder.HasIndex(e => new { e.LabID, e.VoucherDate });
            builder.HasIndex(e => new { e.LabID, e.VoucherNumber });
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}