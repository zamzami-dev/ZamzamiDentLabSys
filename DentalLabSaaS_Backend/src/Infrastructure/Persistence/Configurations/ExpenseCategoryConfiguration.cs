using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class ExpenseCategoryConfiguration : IEntityTypeConfiguration<ExpenseCategory>
    {
        public void Configure(EntityTypeBuilder<ExpenseCategory> builder)
        {
            builder.ToTable("ExpenseCategories");
            builder.HasKey(e => e.ExpenseCategoryID);
            builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
            builder.Property(e => e.NameAr).HasMaxLength(100);
            builder.Property(e => e.Type).HasMaxLength(20).HasConversion<string>();
            builder.Property(e => e.DefaultAmount).HasPrecision(18, 2).HasDefaultValue(0);
            builder.Property(e => e.IsActive).HasDefaultValue(true);
            builder.HasIndex(e => new { e.LabID, e.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasOne(e => e.Lab).WithMany().HasForeignKey(e => e.LabID).OnDelete(DeleteBehavior.Cascade);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}