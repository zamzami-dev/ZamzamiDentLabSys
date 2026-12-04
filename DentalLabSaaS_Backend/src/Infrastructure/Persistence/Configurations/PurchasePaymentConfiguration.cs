using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class PurchasePaymentConfiguration : IEntityTypeConfiguration<PurchasePayment>
    {
        public void Configure(EntityTypeBuilder<PurchasePayment> builder)
        {
            builder.ToTable("PurchasePayments");
            builder.HasKey(e => e.PurchasePaymentID);
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.Property(e => e.PaymentDate).HasColumnType("datetime2");
            builder.HasIndex(e => new { e.LabID, e.PurchaseID });
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}