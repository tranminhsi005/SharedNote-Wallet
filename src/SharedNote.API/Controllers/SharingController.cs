using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Sharing;
using SharedNote.Application.Services.Sharing;
using SharedNote.Domain.Enums;

namespace SharedNote.API.Controllers;

[ApiController]
[Route("api/notes/{noteId:guid}/shares")]
[Authorize]
public sealed class SharingController : ControllerBase
{
    private readonly ISharingService _sharingService;

    public SharingController(
        ISharingService sharingService)
    {
        _sharingService = sharingService;
    }

    [HttpPost]
    public async Task<ActionResult<
        ApiResponse<SharedUserResponse>>> Share(
        Guid noteId,
        ShareNoteRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _sharingService.ShareAsync(
                noteId,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<SharedUserResponse>.Success(
                result,
                "Note shared successfully."));
    }

    [HttpGet]
    public async Task<ActionResult> GetShares(
        Guid noteId,
        CancellationToken cancellationToken)
    {
        var result =
            await _sharingService.GetSharesAsync(
                noteId,
                cancellationToken);

        return Ok(
            new
            {
                data = result
            });
    }

    [HttpPut("{userId:guid}")]
    public async Task<ActionResult<
        ApiResponse<SharedUserResponse>>> ChangePermission(
        Guid noteId,
        Guid userId,
        NotePermission permission,
        CancellationToken cancellationToken)
    {
        var result =
            await _sharingService.ChangePermissionAsync(
                noteId,
                userId,
                permission,
                cancellationToken);

        return Ok(
            ApiResponse<SharedUserResponse>.Success(
                result,
                "Permission updated successfully."));
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Revoke(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await _sharingService.RevokeAsync(
            noteId,
            userId,
            cancellationToken);

        return NoContent();
    }
}