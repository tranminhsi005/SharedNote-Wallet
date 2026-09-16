using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class AuditLogRepository
    : IAuditLogRepository
{
    private readonly AppDbContext _context;

    public AuditLogRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        await _context.AuditLogs.AddAsync(
            auditLog,
            cancellationToken);
    }

    public Task<List<AuditLog>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        return _context.AuditLogs
            .AsNoTracking()
            .Where(x => x.Id == noteId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(
                cancellationToken);
    }
}