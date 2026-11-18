using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CaseItemConfiguration : IEntityTypeConfiguration<CaseItem>
    {
        public void Configure(EntityTypeBuilder<CaseItem> builder)
        {
            builder.ToTable("CaseItems");
            builder.HasKey(e => e.ItemID);
            builder.Property(e => e.ToothNumbers).HasMaxLength(100).IsRequired();
            builder.Property(e => e.ShadeNote).HasMaxLength(100);
            builder.Property(e => e.Quantity).HasDefaultValue(1);
            builder.Property(e => e.UnitPrice).HasPrecision(10, 2).HasDefaultValue(0);
            builder.Property(e => e.Notes).HasMaxLength(300);
            builder.HasOne(e => e.Case).WithMany(c => c.CaseItems).HasForeignKey(e => e.CaseID);
            builder.HasOne(e => e.Product).WithMany(p => p.CaseItems).HasForeignKey(e => e.ProductID);
            builder.HasOne(e => e.Shade).WithMany(s => s.CaseItems).HasForeignKey(e => e.ShadeID);
        }
    }
}