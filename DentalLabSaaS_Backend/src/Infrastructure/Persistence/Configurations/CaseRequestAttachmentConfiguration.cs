using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class CaseRequestAttachmentConfiguration : IEntityTypeConfiguration<CaseRequestAttachment>
    {
        public void Configure(EntityTypeBuilder<CaseRequestAttachment> builder)
        {
            builder.ToTable("CaseRequestAttachments");
            builder.HasKey(e => e.AttachmentID);
            builder.Property(e => e.FileName).HasMaxLength(255).IsRequired();
            builder.Property(e => e.StoredFileName).HasMaxLength(255).IsRequired();
            builder.Property(e => e.ContentType).HasMaxLength(120).IsRequired();

            builder.HasOne(e => e.CaseRequest)
                .WithMany(r => r.Attachments)
                .HasForeignKey(e => e.CaseRequestID)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
