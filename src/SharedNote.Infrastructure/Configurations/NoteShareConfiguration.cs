using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Configurations;

public class NoteShareConfiguration
    : IEntityTypeConfiguration<NoteShare>
{
    public void Configure(EntityTypeBuilder<NoteShare> builder)
    {
        builder.ToTable("note_shares");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Permission)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.NoteId,
            x.UserId
        })
        .IsUnique();

        builder.HasIndex(x => x.UserId);
    }
}