using SharedNote.Domain.Enums;

namespace SharedNote.Domain.Entities;

public sealed class AuditLog
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public AuditAction Action { get; private set; }

    public string EntityType { get; private set; }

    public Guid EntityId { get; private set; }

    public Guid? NoteId { get; private set; }

    public string? Details { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private AuditLog()
    {
        EntityType = string.Empty;
    }

    public AuditLog(
        Guid userId,
        AuditAction action,
        string entityType,
        Guid entityId,
        Guid? noteId,
        string? details)
    {
        Id = Guid.NewGuid();

        UserId = userId;

        Action = action;

        EntityType = entityType;

        EntityId = entityId;

        NoteId = noteId;

        Details = details;

        CreatedAt = DateTime.UtcNow;
    }
}