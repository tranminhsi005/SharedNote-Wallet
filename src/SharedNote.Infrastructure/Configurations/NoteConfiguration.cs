using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Configurations;

public class NoteConfiguration
    : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("notes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Content)
            .IsRequired();

        builder.Property(x => x.Color)
            .HasMaxLength(20);

        builder.Property(x => x.IsPinned)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.Property(x => x.ExpiresAt);
        builder.Property(x => x.HasRecurringReminder).IsRequired();
        builder.Property(x => x.RecurrenceUnit).HasMaxLength(10);
        builder.Property(x => x.RecurrenceInterval);
        builder.Property(x => x.RecurrenceAt);

        builder.Property(x => x.Version)
            .IsRequired();

        builder.HasIndex(x => x.OwnerId);

        builder.HasIndex(x => x.UpdatedAt);

        builder.HasIndex(x => x.ExpiresAt);

        builder.HasIndex(x => x.DeletedAt);

        builder.HasIndex(x => new
        {
            x.OwnerId,
            x.DeletedAt
        });

        builder.HasMany(x => x.Todos)
            .WithOne(x => x.Note)
            .HasForeignKey(x => x.NoteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Shares)
            .WithOne(x => x.Note)
            .HasForeignKey(x => x.NoteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Comments)
            .WithOne()
            .HasForeignKey(x => x.NoteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.NoteTags)
            .WithOne(x => x.Note)
            .HasForeignKey(x => x.NoteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Versions)
            .WithOne(x => x.Note)
            .HasForeignKey(x => x.NoteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
