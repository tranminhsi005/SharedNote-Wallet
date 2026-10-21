using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.DTOs.Wallets.Transactions;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wallets/{walletId}/transactions")]
public class WalletTransactionsController : ControllerBase
{
    private readonly IWalletTransactionService _walletTransactionService;

    public WalletTransactionsController(
        IWalletTransactionService walletTransactionService)
    {
        _walletTransactionService = walletTransactionService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
    Guid walletId,
    [FromQuery] GetWalletTransactionsRequest request)
    {
        var result =
            await _walletTransactionService
                .GetAllAsync(
                    walletId,
                    request);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid walletId,
        Guid id)
    {
        var result =
            await _walletTransactionService.GetByIdAsync(
                walletId,
                id);

        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        Guid walletId,
        CreateWalletTransactionRequest request)
    {
        var result =
            await _walletTransactionService.CreateAsync(
                walletId,
                request);

        return CreatedAtAction(
            nameof(GetById),
            new
            {
                walletId = walletId,
                id = result.Id
            },
            result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
    Guid walletId,
    Guid id,
    UpdateWalletTransactionRequest request)
    {
        var result =
            await _walletTransactionService.UpdateAsync(
                walletId,
                id,
                request);

        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid walletId,
        Guid id)
    {
        await _walletTransactionService.DeleteAsync(
            walletId,
            id);

        return NoContent();
    }
}