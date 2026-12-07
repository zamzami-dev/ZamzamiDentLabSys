using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ProductStageConfiguration : IEntityTypeConfiguration<ProductStage>
    {
        public void Configure(EntityTypeBuilder<ProductStage> builder)
        {
            builder.ToTable("ProductStages");
            builder.HasKey(e => e.ProductStageID);
            builder.HasIndex(e => new { e.ProductID, e.StageTypeID }).IsUnique();
            builder.HasIndex(e => new { e.ProductID, e.SortOrder });
            builder.HasOne(e => e.Product)
                .WithMany(p => p.ProductStages)
                .HasForeignKey(e => e.ProductID)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(e => e.StageType)
                .WithMany()
                .HasForeignKey(e => e.StageTypeID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
