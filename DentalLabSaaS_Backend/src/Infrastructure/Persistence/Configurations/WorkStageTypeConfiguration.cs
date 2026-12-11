using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class WorkStageTypeConfiguration : IEntityTypeConfiguration<WorkStageType>
    {
        public void Configure(EntityTypeBuilder<WorkStageType> builder)
        {
            builder.ToTable("WorkStageTypes");
            builder.HasKey(e => e.StageTypeID);
            builder.Property(e => e.StageName).HasMaxLength(100).IsRequired();
            builder.Property(e => e.StageNameAr).HasMaxLength(100);
            builder.Property(e => e.Phase)
                .HasMaxLength(20)
                .HasConversion<string>()
                .HasDefaultValue(StagePhase.Any);
        }
    }
}
