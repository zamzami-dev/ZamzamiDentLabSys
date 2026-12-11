using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CaseConfiguration : IEntityTypeConfiguration<Case>
    {
        public void Configure(EntityTypeBuilder<Case> builder)
        {
            builder.ToTable("Cases");
            builder.HasKey(e => e.CaseID);
            builder.Property(e => e.CaseNumber).HasMaxLength(30).IsRequired();
            builder.Property(e => e.PatientNameFree).HasMaxLength(150);
            builder.Property(e => e.Priority).HasMaxLength(15).HasConversion<string>();
            builder.Property(e => e.Status).HasMaxLength(25).HasConversion<string>();
            builder.Property(e => e.TrialStatus)
                .HasMaxLength(25)
                .HasConversion<string>()
                .HasDefaultValue(TrialStatus.NotRequired);
            builder.Property(e => e.CurrentTrialRound).HasDefaultValue(0);
            builder.Property(e => e.ClinicalNotes).HasMaxLength(1000);
            builder.Property(e => e.SpecialInstructions).HasMaxLength(500);
            builder.Property(e => e.PanImageURL).HasMaxLength(500);
            builder.Property(e => e.ImpressionType).HasMaxLength(40);
            builder.Property(e => e.TotalPrice).HasPrecision(12, 2).HasDefaultValue(0);
            builder.Property(e => e.TotalCost).HasPrecision(12, 2).HasDefaultValue(0);
            builder.HasIndex(e => new { e.LabID, e.CaseNumber }).IsUnique();
            builder.HasIndex(e => new { e.LabID, e.Status, e.DueDate });
            builder.HasIndex(e => new { e.ClinicID, e.ReceivedDate });
            builder.HasOne(e => e.Lab).WithMany(l => l.Cases).HasForeignKey(e => e.LabID);
            builder.HasOne(e => e.Clinic).WithMany(c => c.Cases).HasForeignKey(e => e.ClinicID);
            builder.HasOne(e => e.Dentist).WithMany(d => d.Cases).HasForeignKey(e => e.DentistID);
            builder.HasOne(e => e.Patient).WithMany(p => p.Cases).HasForeignKey(e => e.PatientID);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}