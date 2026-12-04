using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CustodySettlementConfiguration : IEntityTypeConfiguration<CustodySettlement>
    {
        public void Configure(EntityTypeBuilder<CustodySettlement> builder)
        {
            builder.ToTable("CustodySettlements");
            builder.HasKey(e => e.SettlementID);
            builder.Property(e => e.AmountSpent).HasPrecision(18, 2);
            builder.Property(e => e.AmountReturned).HasPrecision(18, 2);
            builder.Property(e => e.SettlementDate).HasColumnType("datetime2");
            builder.HasIndex(e => new { e.CustodyID, e.SettlementDate });
            builder.HasOne(e => e.Custody).WithMany(e => e.Settlements)
                .HasForeignKey(e => e.CustodyID).OnDelete(DeleteBehavior.Cascade);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}