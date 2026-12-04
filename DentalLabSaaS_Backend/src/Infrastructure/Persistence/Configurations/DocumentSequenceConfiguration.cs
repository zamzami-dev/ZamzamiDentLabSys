using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    public class DocumentSequenceConfiguration : IEntityTypeConfiguration<DocumentSequence>
    {
        public void Configure(EntityTypeBuilder<DocumentSequence> builder)
        {
            builder.ToTable("DocumentSequences");
            builder.HasKey(e => e.DocumentSequenceID);
            builder.Property(e => e.DocumentType).HasMaxLength(20).IsRequired();
            builder.HasIndex(e => new { e.LabID, e.DocumentType, e.Year }).IsUnique();
        }
    }
}
