using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CustodyConfiguration : IEntityTypeConfiguration<Custody>
    {
        public void Configure(EntityTypeBuilder<Custody> builder)
        {
            builder.ToTable("Custodies");
            builder.HasKey(e => e.CustodyID);
            builder.Property(e => e.CustodyNumber).HasMaxLength(30);
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.Property(e => e.CustodyDate).HasColumnType("datetime2");
            builder.Property(e => e.Status).HasMaxLength(20).HasConversion<string>();
            builder.Property(e => e.Purpose).HasMaxLength(500);
            builder.Property(e => e.Notes).HasMaxLength(500);
            builder.HasIndex(e => new { e.LabID, e.CustodyDate });
            builder.HasIndex(e => new { e.LabID, e.CustodyNumber });
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}