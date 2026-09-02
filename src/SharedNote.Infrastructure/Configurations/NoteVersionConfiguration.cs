using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Configurations;

public class NoteVersionConfiguration
    : IEntityTypeConfiguration<NoteVersion>
{
    public void Configure(EntityTypeBuilder<NoteVersion> builder)
    {
        builder.ToTable("note_versions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.VersionNumber)
            .IsRequired();

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Content)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.NoteId,
            x.VersionNumber
        })
        .IsUnique();

        builder.HasIndex(x => x.CreatedBy);
    }
}