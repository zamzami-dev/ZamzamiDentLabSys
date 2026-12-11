using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class LabConfiguration : IEntityTypeConfiguration<Lab>
    {
        public void Configure(EntityTypeBuilder<Lab> builder)
        {
            builder.ToTable("Labs");
            builder.HasKey(e => e.LabID);
            builder.Property(e => e.LabCode).HasMaxLength(20).IsRequired();
            builder.Property(e => e.LabName).HasMaxLength(150).IsRequired();
            builder.Property(e => e.LabNameAr).HasMaxLength(150);
            builder.Property(e => e.OwnerName).HasMaxLength(100).IsRequired();
            builder.Property(e => e.OwnerNameAr).HasMaxLength(100);
            builder.Property(e => e.Phone).HasMaxLength(20);
            builder.Property(e => e.Email).HasMaxLength(150);
            builder.Property(e => e.Address).HasMaxLength(300);
            builder.Property(e => e.AddressAr).HasMaxLength(300);
            builder.Property(e => e.Country).HasMaxLength(60);
            builder.Property(e => e.CountryAr).HasMaxLength(60);
            builder.Property(e => e.City).HasMaxLength(80);
            builder.Property(e => e.CityAr).HasMaxLength(80);
            builder.Property(e => e.LogoURL).HasMaxLength(500);
            builder.Property(e => e.PrintHeaderText).HasMaxLength(500);
            builder.Property(e => e.PrintHeaderTextAr).HasMaxLength(500);
            builder.Property(e => e.PrintFooterText).HasMaxLength(500);
            builder.Property(e => e.PrintFooterTextAr).HasMaxLength(500);
            builder.Property(e => e.PrintPaperSize).HasMaxLength(20).HasDefaultValue("A4");
            builder.Property(e => e.PrintOrientation).HasMaxLength(20).HasDefaultValue("Portrait");
            builder.Property(e => e.PrintShowLogo).HasDefaultValue(true);
            builder.Property(e => e.PrintShowLabName).HasDefaultValue(true);
            builder.Property(e => e.PrintShowAddress).HasDefaultValue(true);
            builder.Property(e => e.PrintShowPhone).HasDefaultValue(true);
            builder.Property(e => e.PrintShowEmail).HasDefaultValue(true);
            builder.Property(e => e.PrintShowDate).HasDefaultValue(true);
            builder.Property(e => e.PrintShowUserName).HasDefaultValue(true);
            builder.Property(e => e.PrintShowPageNumbers).HasDefaultValue(true);
            builder.Property(e => e.Currency).HasMaxLength(3).IsRequired().HasDefaultValue("YER");
            builder.Property(e => e.TrialSlaDays).HasDefaultValue(3);
            builder.Property(e => e.SubscriptionPlan).HasMaxLength(30).HasConversion<string>();
            builder.HasIndex(e => e.LabCode).IsUnique();
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}