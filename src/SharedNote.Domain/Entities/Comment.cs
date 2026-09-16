namespace SharedNote.Domain.Entities;

public sealed class Comment
{
    public Guid Id { get; private set; }

    public Guid NoteId { get; private set; }

    public Guid UserId { get; private set; }

    public string Content { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    private Comment()
    {
        Content = string.Empty;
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

    public void Update(
        string content)
    {
        Content = content;

        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        DeletedAt = DateTime.UtcNow;

        UpdatedAt = DateTime.UtcNow;
    }
}