namespace SharedNote.Application.DTOs.WalletAuditLogs;

public class WalletAuditLogResponse
{
    public Guid Id { get; set; }

    public Guid WalletId { get; set; }

    public Guid? UserId { get; set; }

    public string? UserName { get; set; }

    public string Action { get; set; } = null!;

    public string EntityType { get; set; } = null!;

    public Guid? EntityId { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public DateTime CreatedAt { get; set; }
}
