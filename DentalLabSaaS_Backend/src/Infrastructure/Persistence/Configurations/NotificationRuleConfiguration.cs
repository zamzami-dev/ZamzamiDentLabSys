using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class NotificationRuleConfiguration : IEntityTypeConfiguration<NotificationRule>
    {
        public void Configure(EntityTypeBuilder<NotificationRule> builder)
        {
            builder.ToTable("NotificationRules");
            builder.HasKey(e => e.NotificationRuleID);
            builder.Property(e => e.Type).HasMaxLength(40).HasConversion<string>();
            builder.Property(e => e.Name).HasMaxLength(150);
            builder.HasIndex(e => new { e.LabID, e.Type, e.IsActive });
            builder.HasOne(e => e.Lab)
                .WithMany(l => l.NotificationRules)
                .HasForeignKey(e => e.LabID)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasMany(e => e.Targets)
                .WithOne(t => t.Rule)
                .HasForeignKey(t => t.NotificationRuleID)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class NotificationRuleTargetConfiguration : IEntityTypeConfiguration<NotificationRuleTarget>
    {
        public void Configure(EntityTypeBuilder<NotificationRuleTarget> builder)
        {
            builder.ToTable("NotificationRuleTargets");
            builder.HasKey(e => e.NotificationRuleTargetID);
            builder.Property(e => e.TargetType).HasMaxLength(20).HasConversion<string>();
            builder.Property(e => e.PermissionKey).HasMaxLength(100);
            builder.HasIndex(e => new { e.NotificationRuleID, e.TargetType });
            builder.HasOne(e => e.Role)
                .WithMany()
                .HasForeignKey(e => e.RoleID)
                .OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserID)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
