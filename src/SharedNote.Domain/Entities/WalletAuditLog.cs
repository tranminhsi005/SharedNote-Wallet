namespace SharedNote.Domain.Entities;

public class WalletAuditLog
{
    public Guid Id { get; private set; }

    public Guid WalletId { get; private set; }

    public Guid? UserId { get; private set; }

    public string Action { get; private set; } = null!;

    public string EntityType { get; private set; } = null!;

    public Guid? EntityId { get; private set; }

    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private WalletAuditLog()
    {
    }

    public WalletAuditLog(
        Guid walletId,
        Guid? userId,
        string action,
        string entityType,
        Guid? entityId,
        string? oldValue,
        string? newValue)
    {
        Id = Guid.NewGuid();

        WalletId = walletId;
        UserId = userId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;

        OldValue = oldValue;
        NewValue = newValue;

        CreatedAt = DateTime.UtcNow;
    }
}