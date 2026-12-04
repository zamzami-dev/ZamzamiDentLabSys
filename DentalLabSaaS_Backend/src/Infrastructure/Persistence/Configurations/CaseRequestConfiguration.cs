using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CaseRequestConfiguration : IEntityTypeConfiguration<CaseRequest>
    {
        public void Configure(EntityTypeBuilder<CaseRequest> builder)
        {
            builder.ToTable("CaseRequests");
            builder.HasKey(e => e.CaseRequestID);
            builder.Property(e => e.RequestNumber).HasMaxLength(30).IsRequired();
            builder.Property(e => e.PatientNameFree).HasMaxLength(150);
            builder.Property(e => e.Priority).HasMaxLength(15).HasConversion<string>();
            builder.Property(e => e.Status).HasMaxLength(25).HasConversion<string>();
            builder.Property(e => e.ImpressionType).HasMaxLength(40);
            builder.Property(e => e.ClinicalNotes).HasMaxLength(1000);
            builder.Property(e => e.SpecialInstructions).HasMaxLength(500);
            builder.Property(e => e.RejectionReason).HasMaxLength(1000);

            builder.HasIndex(e => new { e.LabID, e.RequestNumber }).IsUnique();
            builder.HasIndex(e => new { e.LabID, e.Status, e.SubmittedAt });
            builder.HasIndex(e => new { e.DentistID, e.Status });

            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Clinic).WithMany().HasForeignKey(e => e.ClinicID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Dentist).WithMany().HasForeignKey(e => e.DentistID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Patient).WithMany().HasForeignKey(e => e.PatientID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.RequestedByUser).WithMany().HasForeignKey(e => e.RequestedByUserID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.ReviewedByUser).WithMany().HasForeignKey(e => e.ReviewedByUserID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Case).WithMany().HasForeignKey(e => e.CaseID).OnDelete(DeleteBehavior.Restrict);

            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}
