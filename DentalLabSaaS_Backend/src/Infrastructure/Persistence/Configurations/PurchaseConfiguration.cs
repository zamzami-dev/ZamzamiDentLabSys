using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
    {
        public void Configure(EntityTypeBuilder<Purchase> builder)
        {
            builder.ToTable("Purchases");
            builder.HasKey(e => e.PurchaseID);
            builder.Property(e => e.PurchaseNumber).HasMaxLength(30);
            builder.Property(e => e.InvoiceNumber).HasMaxLength(50);
            builder.Property(e => e.Notes).HasMaxLength(500);
            builder.Property(e => e.SubTotal).HasPrecision(18, 2);
            builder.Property(e => e.TaxAmount).HasPrecision(18, 2);
            builder.Property(e => e.AmountPaid).HasPrecision(18, 2);
            builder.Property(e => e.PurchaseDate).HasColumnType("datetime2");
            builder.Property(e => e.DueDate).HasColumnType("datetime2");
            builder.Property(e => e.ReceivedAt).HasColumnType("datetime2");
            builder.Ignore(e => e.TotalAmount);
            builder.HasIndex(e => new { e.LabID, e.PurchaseDate });
            builder.HasIndex(e => new { e.LabID, e.PurchaseNumber });
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.Supplier).WithMany(s => s.Purchases).HasForeignKey(e => e.SupplierID).OnDelete(DeleteBehavior.Restrict);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}
