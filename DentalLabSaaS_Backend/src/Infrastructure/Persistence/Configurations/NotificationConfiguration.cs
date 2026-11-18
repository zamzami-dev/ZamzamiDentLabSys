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
            builder.HasIndex(e => new { e.UserID, e.IsRead, e.CreatedAt });
            builder.HasOne(e => e.Lab).WithMany(l => l.Notifications).HasForeignKey(e => e.LabID);
            builder.HasOne(e => e.User).WithMany(u => u.Notifications).HasForeignKey(e => e.UserID);
        }
    }
}