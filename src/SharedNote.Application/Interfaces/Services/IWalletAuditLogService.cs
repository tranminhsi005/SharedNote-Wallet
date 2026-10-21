using SharedNote.Application.DTOs.WalletAuditLogs;

namespace SharedNote.Application.Interfaces.Services;

public interface IWalletAuditLogService
{
    Task LogAsync(
        Guid walletId,
        string action,
        string entityType,
        Guid? entityId,
        object? oldValue,
        object? newValue);

    Task<WalletAuditLogPagedResponse> GetAllAsync(
        Guid walletId,
        GetWalletAuditLogsRequest request);
}