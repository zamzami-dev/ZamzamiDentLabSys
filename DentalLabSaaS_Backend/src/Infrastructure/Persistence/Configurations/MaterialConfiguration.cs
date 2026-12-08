using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class MaterialConfiguration : IEntityTypeConfiguration<Material>
    {
        public void Configure(EntityTypeBuilder<Material> builder)
        {
            builder.ToTable("Materials");
            builder.HasKey(e => e.MaterialID);
            builder.Property(e => e.MaterialName).HasMaxLength(150).IsRequired();
            builder.Property(e => e.MaterialNameAr).HasMaxLength(150);
            builder.Property(e => e.MaterialType).HasMaxLength(60).HasConversion<string>();
            builder.Property(e => e.Unit).HasMaxLength(20).IsRequired();
            builder.Property(e => e.QtyOnHand).HasPrecision(12, 3).HasDefaultValue(0);
            builder.Property(e => e.MinStockLevel).HasPrecision(12, 3).HasDefaultValue(0);
            builder.Property(e => e.ReorderQty).HasPrecision(12, 3).HasDefaultValue(0);
            builder.Property(e => e.UnitCost).HasPrecision(10, 4).HasDefaultValue(0);
            builder.HasIndex(e => new { e.LabID, e.QtyOnHand, e.MinStockLevel });
            builder.HasOne(e => e.Lab).WithMany(l => l.Materials).HasForeignKey(e => e.LabID);
            builder.HasOne(e => e.Supplier).WithMany(s => s.Materials).HasForeignKey(e => e.SupplierID);
            builder.HasOne(e => e.UnitEntity).WithMany(u => u.Materials).HasForeignKey(e => e.UnitID).OnDelete(DeleteBehavior.SetNull);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}