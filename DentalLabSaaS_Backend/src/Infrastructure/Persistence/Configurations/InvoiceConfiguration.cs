using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
    {
        public void Configure(EntityTypeBuilder<Invoice> builder)
        {
            builder.ToTable("Invoices");
            builder.HasKey(e => e.InvoiceID);
            builder.Property(e => e.InvoiceNumber).HasMaxLength(30).IsRequired();
            builder.Property(e => e.Status).HasMaxLength(20).HasConversion<string>();
            builder.Property(e => e.Notes).HasMaxLength(500);
            builder.Property(e => e.SubTotal).HasPrecision(12, 2).HasDefaultValue(0);
            builder.Property(e => e.DiscountAmount).HasPrecision(12, 2).HasDefaultValue(0);
            builder.Property(e => e.TaxAmount).HasPrecision(12, 2).HasDefaultValue(0);
            builder.Property(e => e.AmountPaid).HasPrecision(12, 2).HasDefaultValue(0);
            builder.HasIndex(e => new { e.LabID, e.InvoiceNumber }).IsUnique();
            builder.HasIndex(e => new { e.ClinicID, e.Status, e.DueDate });
            builder.HasOne(e => e.Lab).WithMany(l => l.Invoices).HasForeignKey(e => e.LabID);
            builder.HasOne(e => e.Clinic).WithMany(c => c.Invoices).HasForeignKey(e => e.ClinicID);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}