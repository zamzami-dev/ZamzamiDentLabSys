using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class MeasurementUnitConfiguration : IEntityTypeConfiguration<MeasurementUnit>
    {
        public void Configure(EntityTypeBuilder<MeasurementUnit> builder)
        {
            builder.ToTable("Units");
            builder.HasKey(e => e.UnitID);
            builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
            builder.Property(e => e.NameAr).HasMaxLength(100);
            builder.Property(e => e.Symbol).HasMaxLength(20);
            builder.Property(e => e.IsActive).HasDefaultValue(true);
            builder.HasIndex(e => new { e.LabID, e.Name }).IsUnique();
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
