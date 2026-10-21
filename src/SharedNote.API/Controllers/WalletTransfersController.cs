using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.DTOs.Wallets.Transfers;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
public class WalletTransfersController : ControllerBase
{
    private readonly IWalletTransferService _walletTransferService;

    public WalletTransfersController(
        IWalletTransferService walletTransferService)
    {
        _walletTransferService =
            walletTransferService;
    }

    [HttpPost("api/wallet-transfers")]
    public async Task<IActionResult> Create(
        CreateWalletTransferRequest request)
    {
        var result =
            await _walletTransferService
                .CreateAsync(request);

        return CreatedAtAction(
            nameof(GetById),
            new
            {
                id = result.Id
            },
            result);
    }

    [HttpGet("api/wallets/{walletId}/transfers")]
    public async Task<IActionResult> GetByWalletId(
        Guid walletId)
    {
        var result =
            await _walletTransferService
                .GetByWalletIdAsync(walletId);

        return Ok(result);
    }

    [HttpGet("api/wallet-transfers/{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id)
    {
        var result =
            await _walletTransferService
                .GetByIdAsync(id);

        return Ok(result);
    }
}