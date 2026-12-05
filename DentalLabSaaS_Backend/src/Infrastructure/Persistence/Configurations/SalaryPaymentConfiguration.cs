using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class SalaryPaymentConfiguration : IEntityTypeConfiguration<SalaryPayment>
    {
        public void Configure(EntityTypeBuilder<SalaryPayment> builder)
        {
            builder.ToTable("SalaryPayments");
            builder.HasKey(e => e.SalaryPaymentID);
            builder.Property(e => e.SalaryNumber).HasMaxLength(30).IsRequired();
            builder.HasIndex(e => new { e.LabID, e.SalaryNumber }).IsUnique();
            builder.Property(e => e.BasicSalary).HasPrecision(18, 2);
            builder.Property(e => e.Allowances).HasPrecision(18, 2);
            builder.Property(e => e.Deductions).HasPrecision(18, 2);
            builder.Property(e => e.NetAmount).HasPrecision(18, 2);
            builder.Property(e => e.PaymentDate).HasColumnType("datetime2");
            builder.Property(e => e.Status).HasMaxLength(20).HasConversion<string>();
            builder.Property(e => e.EmployeeType).HasMaxLength(20).HasConversion<string>();
            builder.HasIndex(e => new { e.LabID, e.PeriodYear, e.PeriodMonth });
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}