using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Wallets;
using SharedNote.Application.Services.Wallets;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wallets/{walletId:guid}/members")]
public sealed class WalletMembersController : ControllerBase
{
    private readonly IWalletMemberService _memberService;

    public WalletMembersController(
        IWalletMemberService memberService)
    {
        _memberService = memberService;
    }

    [HttpGet]
    public async Task<ActionResult> GetAll(
        Guid walletId,
        CancellationToken cancellationToken)
    {
        var result =
            await _memberService.GetAllAsync(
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
        ApiResponse<WalletMemberResponse>>> Add(
        Guid walletId,
        AddWalletMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _memberService.AddAsync(
                walletId,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<WalletMemberResponse>.Success(
                result,
                "Wallet member added successfully."));
    }

    [HttpPut("{userId:guid}")]
    public async Task<ActionResult<
        ApiResponse<WalletMemberResponse>>> UpdateRole(
        Guid walletId,
        Guid userId,
        UpdateWalletMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _memberService.UpdateRoleAsync(
                walletId,
                userId,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<WalletMemberResponse>.Success(
                result,
                "Wallet member role updated successfully."));
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Remove(
        Guid walletId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await _memberService.RemoveAsync(
            walletId,
            userId,
            cancellationToken);

        return NoContent();
    }
}