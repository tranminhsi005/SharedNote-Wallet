using SharedNote.Domain.Enums;

namespace SharedNote.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; private set; }

    public Guid? UserId { get; private set; }

    public string EntityType { get; private set; } = null!;

    public Guid EntityId { get; private set; }

    public AuditAction Action { get; private set; }

    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public User? User { get; private set; }

    private AuditLog()
    {
    }

    public AuditLog(
        Guid? userId,
        string entityType,
        Guid entityId,
        AuditAction action,
        string? oldValue,
        string? newValue)
    {
        Id = Guid.NewGuid();

        UserId = userId;
        EntityType = entityType;
        EntityId = entityId;
        Action = action;
        OldValue = oldValue;
        NewValue = newValue;

        CreatedAt = DateTime.UtcNow;
    }
}