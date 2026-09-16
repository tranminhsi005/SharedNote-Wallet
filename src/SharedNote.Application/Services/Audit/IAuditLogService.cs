using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Audit;

public interface IAuditLogService
{
    Task LogAsync(
        AuditAction action,
        string entityType,
        Guid entityId,
        Guid? noteId,
        string? details,
        CancellationToken cancellationToken = default);
}