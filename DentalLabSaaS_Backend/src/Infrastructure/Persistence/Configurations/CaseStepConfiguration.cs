using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CaseStepConfiguration : IEntityTypeConfiguration<CaseStep>
    {
        public void Configure(EntityTypeBuilder<CaseStep> builder)
        {
            builder.ToTable("CaseSteps");
            builder.HasKey(e => e.StepID);
            builder.Property(e => e.AttemptNumber).HasDefaultValue(1);
            builder.Property(e => e.Remarks).HasMaxLength(1000);
            builder.HasIndex(e => new { e.CaseID, e.ItemID, e.SortOrder });
            builder.HasIndex(e => new { e.TechnicianID, e.Status, e.DueAt });
        }
    }
}
