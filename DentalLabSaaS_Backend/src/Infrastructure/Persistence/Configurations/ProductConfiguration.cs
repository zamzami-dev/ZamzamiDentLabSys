using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            // The UnitID property is not discoverable by EF's FK conventions because the
            // navigation is named UnitEntity, so the relationship is mapped explicitly.
            builder.HasOne(e => e.UnitEntity)
                .WithMany(u => u.Products)
                .HasForeignKey(e => e.UnitID)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
