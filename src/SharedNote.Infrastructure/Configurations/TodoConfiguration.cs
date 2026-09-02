using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Configurations;

public class TodoConfiguration
    : IEntityTypeConfiguration<Todo>
{
    public void Configure(EntityTypeBuilder<Todo> builder)
    {
        builder.ToTable("todos");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(2000);

        builder.Property(x => x.Priority)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.DueDate);

        builder.Property(x => x.Position)
            .IsRequired();

        builder.Property(x => x.IsCompleted)
            .IsRequired();

        builder.HasIndex(x => x.NoteId);

        builder.HasIndex(x => x.DueDate);

        builder.HasIndex(x => x.IsCompleted);

        builder.HasIndex(x => new
        {
            x.NoteId,
            x.Position
        });
    }
}