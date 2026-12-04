using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CaseRequestItemConfiguration : IEntityTypeConfiguration<CaseRequestItem>
    {
        public void Configure(EntityTypeBuilder<CaseRequestItem> builder)
        {
            builder.ToTable("CaseRequestItems");
            builder.HasKey(e => e.CaseRequestItemID);
            builder.Property(e => e.ToothNumbers).HasMaxLength(100).IsRequired();
            builder.Property(e => e.ShadeNote).HasMaxLength(100);
            builder.Property(e => e.Notes).HasMaxLength(500);
            builder.Property(e => e.UnitPrice).HasPrecision(12, 2);

            builder.HasOne(e => e.CaseRequest)
                .WithMany(r => r.Items)
                .HasForeignKey(e => e.CaseRequestID)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(e => e.Product).WithMany().HasForeignKey(e => e.ProductID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Shade).WithMany().HasForeignKey(e => e.ShadeID).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
