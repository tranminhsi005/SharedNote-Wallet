using SharedNote.Application.DTOs.WalletAuditLogs;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IWalletAuditLogRepository
{
    Task AddAsync(WalletAuditLog auditLog);

    Task<WalletAuditLogPagedResponse> GetPagedAsync(
        Guid walletId,
        GetWalletAuditLogsRequest request);
}