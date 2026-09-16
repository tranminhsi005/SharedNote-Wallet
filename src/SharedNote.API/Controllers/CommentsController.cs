using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Comments;
using SharedNote.Application.Services.Comments;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class CommentsController : ControllerBase
{
    private readonly ICommentService _commentService;

    public CommentsController(
        ICommentService commentService)
    {
        _commentService = commentService;
    }

    [HttpPost("notes/{noteId:guid}/comments")]
    public async Task<ActionResult<
        ApiResponse<CommentResponse>>> Create(
        Guid noteId,
        CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _commentService.CreateAsync(
                noteId,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<CommentResponse>.Success(
                result,
                "Comment created successfully."));
    }

    [HttpGet("notes/{noteId:guid}/comments")]
    public async Task<ActionResult> GetByNoteId(
        Guid noteId,
        CancellationToken cancellationToken)
    {
        var result =
            await _commentService.GetByNoteIdAsync(
                noteId,
                cancellationToken);

        return Ok(
            new
            {
                data = result
            });
    }

    [HttpPut("comments/{id:guid}")]
    public async Task<ActionResult<
        ApiResponse<CommentResponse>>> Update(
        Guid id,
        UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _commentService.UpdateAsync(
                id,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<CommentResponse>.Success(
                result,
                "Comment updated successfully."));
    }

    [HttpDelete("comments/{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _commentService.DeleteAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}