using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
    {
        public void Configure(EntityTypeBuilder<Expense> builder)
        {
            builder.ToTable("Expenses");
            builder.HasKey(e => e.ExpenseID);
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.Property(e => e.ExpenseNumber).HasMaxLength(30).IsRequired();
            builder.Property(e => e.ExpenseDate).HasColumnType("datetime2");
            builder.Property(e => e.Reference).HasMaxLength(100);
            builder.Property(e => e.Notes).HasMaxLength(500);
            builder.Property(e => e.Status).HasMaxLength(20).HasConversion<string>();
            builder.HasIndex(e => new { e.LabID, e.ExpenseDate });
            builder.HasIndex(e => new { e.LabID, e.ExpenseNumber }).IsUnique();
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(e => e.ExpenseCategory).WithMany(e => e.Expenses)
                .HasForeignKey(e => e.ExpenseCategoryID).OnDelete(DeleteBehavior.Restrict);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}