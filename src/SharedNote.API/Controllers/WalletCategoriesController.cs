using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Common;
using SharedNote.Application.DTOs.WalletCategories;
using SharedNote.Application.Services.WalletCategories;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wallets/{walletId:guid}/categories")]
public sealed class WalletCategoriesController
    : ControllerBase
{
    private readonly IWalletCategoryService _categoryService;

    public WalletCategoriesController(
        IWalletCategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<ActionResult> GetAll(
        Guid walletId,
        CancellationToken cancellationToken)
    {
        var result =
            await _categoryService.GetAllAsync(
                walletId,
                cancellationToken);

        return Ok(
            new
            {
                data = result
            });
    }

    [HttpPost]
    public async Task<ActionResult<
        ApiResponse<WalletCategoryResponse>>> Create(
        Guid walletId,
        CreateWalletCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _categoryService.CreateAsync(
                walletId,
                request,
                cancellationToken);

        return Created(
            $"/api/wallets/{walletId}/categories/{result.Id}",
            ApiResponse<WalletCategoryResponse>.Success(
                result,
                "Wallet category created successfully."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<
        ApiResponse<WalletCategoryResponse>>> Update(
        Guid walletId,
        Guid id,
        UpdateWalletCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _categoryService.UpdateAsync(
                walletId,
                id,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<WalletCategoryResponse>.Success(
                result,
                "Wallet category updated successfully."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid walletId,
        Guid id,
        CancellationToken cancellationToken)
    {
        await _categoryService.DeleteAsync(
            walletId,
            id,
            cancellationToken);

        return NoContent();
    }
}