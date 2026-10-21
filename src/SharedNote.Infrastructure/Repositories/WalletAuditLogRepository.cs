using Microsoft.EntityFrameworkCore;
using SharedNote.Application.DTOs.WalletAuditLogs;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public class WalletAuditLogRepository : IWalletAuditLogRepository
{
    private readonly AppDbContext _context;

    public WalletAuditLogRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(WalletAuditLog auditLog)
    {
        await _context.WalletAuditLogs.AddAsync(auditLog);
    }

    public async Task<WalletAuditLogPagedResponse> GetPagedAsync(
        Guid walletId,
        GetWalletAuditLogsRequest request)
    {
        var query = _context.WalletAuditLogs
            .AsNoTracking()
            .Where(x => x.WalletId == walletId);

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            query = query.Where(x =>
                x.Action == request.Action);
        }

        if (!string.IsNullOrWhiteSpace(request.EntityType))
        {
            query = query.Where(x =>
                x.EntityType == request.EntityType);
        }

        if (request.FromDate.HasValue)
        {
            query = query.Where(x =>
                x.CreatedAt >= request.FromDate.Value);
        }

        if (request.ToDate.HasValue)
        {
            query = query.Where(x =>
                x.CreatedAt <= request.ToDate.Value);
        }

        var totalItems = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new WalletAuditLogResponse
            {
                Id = x.Id,
                WalletId = x.WalletId,
                UserId = x.UserId,
                UserName = _context.Users
                    .Where(user => user.Id == x.UserId)
                    .Select(user => user.FullName ?? user.Username)
                    .FirstOrDefault(),
                Action = x.Action,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                OldValue = x.OldValue,
                NewValue = x.NewValue,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        var totalPages =
            (int)Math.Ceiling(
                totalItems / (double)request.PageSize);

        return new WalletAuditLogPagedResponse
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalItems = totalItems,
            TotalPages = totalPages
        };
    }
}
