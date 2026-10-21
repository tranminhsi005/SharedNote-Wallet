using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.DTOs.Wallets.Statistics;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wallets/{walletId}")]
public class WalletStatisticsController
    : ControllerBase
{
    private readonly IWalletStatisticsService
        _walletStatisticsService;

    public WalletStatisticsController(
        IWalletStatisticsService walletStatisticsService)
    {
        _walletStatisticsService =
            walletStatisticsService;
    }

    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics(
        Guid walletId,
        [FromQuery]
        GetWalletStatisticsRequest request)
    {
        var result =
            await _walletStatisticsService
                .GetStatisticsAsync(
                    walletId,
                    request);

        return Ok(result);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(
        Guid walletId,
        [FromQuery]
        GetWalletStatisticsRequest request)
    {
        var result =
            await _walletStatisticsService
                .GetDashboardAsync(
                    walletId,
                    request);

        return Ok(result);
    }
}