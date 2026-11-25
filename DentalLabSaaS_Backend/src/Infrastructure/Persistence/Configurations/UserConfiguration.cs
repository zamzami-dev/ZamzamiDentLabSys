using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            // IdentityDbContext maps User to AspNetUsers; keep the configuration aligned
            // with the initial migration and the existing database schema.
            builder.ToTable("AspNetUsers");
            builder.HasKey(e => e.Id);
            builder.Property(e => e.UserName).HasMaxLength(80).IsRequired();
            builder.Property(e => e.PasswordHash).HasMaxLength(256).IsRequired();
            builder.Property(e => e.Email).HasMaxLength(150);
            builder.Property(e => e.FullName).HasMaxLength(120).IsRequired();
            builder.Property(e => e.RoleId);
            builder.Property(e => e.LinkedEntityType).HasMaxLength(20);
            builder.HasIndex(e => new { e.LabID, e.UserName }).IsUnique();
            builder.HasOne(e => e.Lab).WithMany(l => l.Users).HasForeignKey(e => e.LabID);
            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}