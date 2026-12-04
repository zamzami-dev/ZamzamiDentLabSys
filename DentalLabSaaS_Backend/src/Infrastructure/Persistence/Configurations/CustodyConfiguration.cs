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
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.Property(e => e.CustodyDate).HasColumnType("datetime2");
            builder.Property(e => e.Status).HasMaxLength(20).HasConversion<string>();
            builder.HasIndex(e => new { e.LabID, e.CustodyDate });
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}