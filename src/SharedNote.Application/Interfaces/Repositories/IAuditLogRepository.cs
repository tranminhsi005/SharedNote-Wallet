using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IAuditLogRepository
{
    Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default);

    Task<List<AuditLog>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);
}