using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.DTOs.WalletAuditLogs;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wallets/{walletId}/audit-logs")]
public class WalletAuditLogsController : ControllerBase
{
    private readonly IWalletAuditLogService _service;

    public WalletAuditLogsController(
        IWalletAuditLogService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        Guid walletId,
        [FromQuery] GetWalletAuditLogsRequest request)
    {
        var result = await _service.GetAllAsync(
            walletId,
            request);

        return Ok(result);
    }
}