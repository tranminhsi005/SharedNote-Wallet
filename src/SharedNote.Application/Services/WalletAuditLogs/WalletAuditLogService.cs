using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.DTOs.WalletAuditLogs;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Domain.Entities;
using System.Text.Json;

namespace SharedNote.Application.Services.WalletsAuditLogs;

public class WalletAuditLogService : IWalletAuditLogService
{
    private readonly IWalletAuditLogRepository _repository;
    private readonly IWalletAccessService _walletAccessService;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ICurrentUserService _currentUserService;

    public WalletAuditLogService(
    IWalletAuditLogRepository repository,
    IWalletAccessService walletAccessService,
    ICurrentUserService currentUserService)
    {
        _repository = repository;
        _walletAccessService = walletAccessService;
        _currentUserService = currentUserService;

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = false
        };
    }

    public async Task LogAsync(
    Guid walletId,
    string action,
    string entityType,
    Guid? entityId,
    object? oldValue,
    object? newValue)
    {
        var oldJson = Serialize(oldValue);
        var newJson = Serialize(newValue);

        var auditLog = new WalletAuditLog(
            walletId,
            _currentUserService.UserId,
            action,
            entityType,
            entityId,
            oldJson,
            newJson);

        await _repository.AddAsync(auditLog);
    }

    public async Task<WalletAuditLogPagedResponse> GetAllAsync(
        Guid walletId,
        GetWalletAuditLogsRequest request)
    {
        await _walletAccessService.EnsureManageAsync(walletId);

        return await _repository.GetPagedAsync(
            walletId,
            request);
    }

    private string? Serialize(object? value)
    {
        if (value == null)
        {
            return null;
        }

        return JsonSerializer.Serialize(
            value,
            _jsonOptions);
    }
}