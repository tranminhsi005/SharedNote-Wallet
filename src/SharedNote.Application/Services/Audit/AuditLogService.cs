using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Audit;

public sealed class AuditLogService
    : IAuditLogService
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICurrentUserService _currentUserService;

    public AuditLogService(
        IAuditLogRepository auditLogRepository,
        ICurrentUserService currentUserService)
    {
        _auditLogRepository = auditLogRepository;
        _currentUserService = currentUserService;
    }

    public async Task LogAsync(
        AuditAction action,
        string entityType,
        Guid entityId,
        Guid? noteId,
        string? details,
        CancellationToken cancellationToken = default)
    {
        var userId =
            _currentUserService.UserId;

        if (!userId.HasValue)
        {
            return;
        }

        var auditLog = new AuditLog(
            userId.Value,
            action,
            entityType,
            entityId,
            noteId,
            details);

        await _auditLogRepository.AddAsync(
            auditLog,
            cancellationToken);
    }
}