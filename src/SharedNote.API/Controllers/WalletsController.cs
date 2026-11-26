using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Wallets;
using SharedNote.Application.Services.Wallets;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wallets")]
public sealed class WalletsController : ControllerBase
{
    private readonly IWalletService _walletService;

    public WalletsController(
        IWalletService walletService)
    {
        _walletService = walletService;
    }

    [HttpPost]
    public async Task<ActionResult<
        ApiResponse<WalletResponse>>> Create(
        CreateWalletRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _walletService.CreateAsync(
                request,
                cancellationToken);

        return Created(
            $"/api/wallets/{result.Id}",
            ApiResponse<WalletResponse>.Success(
                result,
                "Wallet created successfully."));
    }

    [HttpGet]
    public async Task<ActionResult> GetAll(
        CancellationToken cancellationToken)
    {
        var result =
            await _walletService.GetAllAsync(
                cancellationToken);

        return Ok(
            new
            {
                data = result
            });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<
        ApiResponse<WalletResponse>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result =
            await _walletService.GetByIdAsync(
                id,
                cancellationToken);

        return Ok(
            ApiResponse<WalletResponse>.Success(
                result,
                "Wallet retrieved successfully."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<
        ApiResponse<WalletResponse>>> Update(
        Guid id,
        UpdateWalletRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _walletService.UpdateAsync(
                id,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<WalletResponse>.Success(
                result,
                "Wallet updated successfully."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _walletService.DeleteAsync(
            id,
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}/hide")]
    public async Task<IActionResult> HideShared(Guid id, CancellationToken cancellationToken)
    {
        await _walletService.HideSharedAsync(id, cancellationToken);
        return NoContent();
    }
}
