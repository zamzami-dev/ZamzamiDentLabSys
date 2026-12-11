using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ReworkRequestConfiguration : IEntityTypeConfiguration<ReworkRequest>
    {
        public void Configure(EntityTypeBuilder<ReworkRequest> builder)
        {
            builder.ToTable("ReworkRequests");
            builder.HasKey(e => e.ReworkID);
            builder.Property(e => e.Scope)
                .HasMaxLength(30)
                .HasConversion<string>()
                .HasDefaultValue(ReworkScope.SelectedAndLater);
            builder.Property(e => e.Notes).HasMaxLength(2000);
            builder.Property(e => e.RejectedReason).HasMaxLength(1000);
            builder.Property(e => e.ReworkCost).HasPrecision(12, 2).HasDefaultValue(0);
            builder.HasIndex(e => new { e.LabID, e.Status, e.RequestDate });

            builder.HasOne(e => e.Lab)
                .WithMany()
                .HasForeignKey(e => e.LabID)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.OriginalCase)
                .WithMany()
                .HasForeignKey(e => e.OriginalCaseID)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.NewCase)
                .WithMany(c => c.ReworkRequests)
                .HasForeignKey(e => e.NewCaseID)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(e => e.RequestedByUser)
                .WithMany()
                .HasForeignKey(e => e.RequestedByUserID)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.ApprovedByUser)
                .WithMany()
                .HasForeignKey(e => e.ApprovedByUserID)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.SourceTrial)
                .WithMany()
                .HasForeignKey(e => e.SourceTrialID)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
