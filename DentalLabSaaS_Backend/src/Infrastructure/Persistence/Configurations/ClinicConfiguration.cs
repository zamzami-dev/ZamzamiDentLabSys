using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ClinicConfiguration : IEntityTypeConfiguration<Clinic>
    {
        public void Configure(EntityTypeBuilder<Clinic> builder)
        {
            builder.ToTable("Clinics");
            builder.HasKey(e => e.ClinicID);
            builder.Property(e => e.ClinicName).HasMaxLength(150).IsRequired();
            builder.Property(e => e.ClinicNameAr).HasMaxLength(150);
            builder.Property(e => e.ContactPerson).HasMaxLength(100);
            builder.Property(e => e.Phone).HasMaxLength(20);
            builder.Property(e => e.Email).HasMaxLength(150);
            builder.Property(e => e.Address).HasMaxLength(300);
            builder.Property(e => e.TaxNumber).HasMaxLength(50);
            builder.Property(e => e.PaymentTerms).HasMaxLength(30).HasConversion<string>();
            builder.Property(e => e.BalanceDue).HasPrecision(12, 2).HasDefaultValue(0);
            builder.HasOne(e => e.Lab).WithMany(l => l.Clinics).HasForeignKey(e => e.LabID);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}