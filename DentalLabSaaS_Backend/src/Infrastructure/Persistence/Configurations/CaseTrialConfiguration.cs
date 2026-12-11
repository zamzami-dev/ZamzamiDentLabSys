using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CaseTrialConfiguration : IEntityTypeConfiguration<CaseTrial>
    {
        public void Configure(EntityTypeBuilder<CaseTrial> builder)
        {
            builder.ToTable("CaseTrials");
            builder.HasKey(e => e.TrialID);
            builder.Property(e => e.Status)
                .HasMaxLength(25)
                .HasConversion<string>();
            builder.Property(e => e.DecisionNotes).HasMaxLength(2000);
            builder.HasIndex(e => new { e.CaseID, e.Status });
            builder.HasIndex(e => new { e.CaseID, e.RoundNumber }).IsUnique();
            builder.HasIndex(e => new { e.Status, e.ResponseDueAt });

            builder.HasOne(e => e.Lab)
                .WithMany()
                .HasForeignKey(e => e.LabID)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Case)
                .WithMany(c => c.CaseTrials)
                .HasForeignKey(e => e.CaseID)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(e => e.SentByUser)
                .WithMany()
                .HasForeignKey(e => e.SentByUserID)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.DecisionByUser)
                .WithMany()
                .HasForeignKey(e => e.DecisionByUserID)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }

    public class CaseEventConfiguration : IEntityTypeConfiguration<CaseEvent>
    {
        public void Configure(EntityTypeBuilder<CaseEvent> builder)
        {
            builder.ToTable("CaseEvents");
            builder.HasKey(e => e.EventID);
            builder.Property(e => e.EventType)
                .HasMaxLength(40)
                .HasConversion<string>();
            builder.Property(e => e.FromStatus).HasMaxLength(25);
            builder.Property(e => e.ToStatus).HasMaxLength(25);
            builder.Property(e => e.Remarks).HasMaxLength(1000);
            builder.HasIndex(e => new { e.CaseID, e.PerformedAt });
            builder.HasIndex(e => new { e.CaseStepID, e.PerformedAt });

            builder.HasOne(e => e.Lab)
                .WithMany()
                .HasForeignKey(e => e.LabID)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Case)
                .WithMany(c => c.CaseEvents)
                .HasForeignKey(e => e.CaseID)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(e => e.CaseStep)
                .WithMany()
                .HasForeignKey(e => e.CaseStepID)
                .OnDelete(DeleteBehavior.SetNull);
            builder.HasOne(e => e.CaseTrial)
                .WithMany(t => t.CaseEvents)
                .HasForeignKey(e => e.CaseTrialID)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.ReworkRequest)
                .WithMany()
                .HasForeignKey(e => e.ReworkID)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.PerformedByUser)
                .WithMany()
                .HasForeignKey(e => e.PerformedByUserID)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }

    public class ReworkRequestStepConfiguration : IEntityTypeConfiguration<ReworkRequestStep>
    {
        public void Configure(EntityTypeBuilder<ReworkRequestStep> builder)
        {
            builder.ToTable("ReworkRequestSteps");
            builder.HasKey(e => e.ReworkRequestStepID);
            builder.HasIndex(e => new { e.ReworkID, e.CaseStepID }).IsUnique();
            builder.HasOne(e => e.ReworkRequest)
                .WithMany(r => r.Steps)
                .HasForeignKey(e => e.ReworkID)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(e => e.CaseStep)
                .WithMany(s => s.ReworkRequestSteps)
                .HasForeignKey(e => e.CaseStepID)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
