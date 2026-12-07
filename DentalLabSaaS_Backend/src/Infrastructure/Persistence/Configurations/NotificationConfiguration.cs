using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.ToTable("Notifications");
            builder.HasKey(e => e.NotificationID);
            builder.Property(e => e.Type).HasMaxLength(40).HasConversion<string>();
            builder.Property(e => e.Title).HasMaxLength(150).IsRequired();
            builder.Property(e => e.Body).HasMaxLength(1000);
            builder.Property(e => e.RelatedEntity).HasMaxLength(20);
            builder.Property(e => e.TemplateKey).HasMaxLength(60);
            builder.Property(e => e.TemplateData).HasMaxLength(1000);
            builder.Property(e => e.DedupeKey).HasMaxLength(200);
            builder.HasIndex(e => new { e.LabID, e.UserID, e.IsRead, e.CreatedAt });
            builder.HasIndex(e => new { e.LabID, e.UserID, e.DedupeKey })
                .IsUnique()
                .HasFilter("[DedupeKey] IS NOT NULL AND [UserID] IS NOT NULL");
            builder.HasOne(e => e.Lab).WithMany(l => l.Notifications).HasForeignKey(e => e.LabID);
            builder.HasOne(e => e.User).WithMany(u => u.Notifications).HasForeignKey(e => e.UserID);
            builder.HasOne(e => e.Rule).WithMany().HasForeignKey(e => e.RuleID)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}