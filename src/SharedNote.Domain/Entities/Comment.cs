namespace SharedNote.Domain.Entities;

public class Comment
{
    public Guid Id { get; private set; }

    public Guid NoteId { get; private set; }

    public Guid UserId { get; private set; }

    public string Content { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public Note Note { get; private set; } = null!;

    public User User { get; private set; } = null!;

    private Comment()
    {
    }

    public Comment(
        Guid noteId,
        Guid userId,
        string content)
    {
        Id = Guid.NewGuid();

        NoteId = noteId;
        UserId = userId;
        Content = content;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(string content)
    {
        Content = content;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        if (DeletedAt.HasValue)
        {
            return;
        }

        DeletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}