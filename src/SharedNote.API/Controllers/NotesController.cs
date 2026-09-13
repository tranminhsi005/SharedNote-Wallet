using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Notes;
using SharedNote.Application.Services.Notes;

namespace SharedNote.API.Controllers;

[ApiController]
[Route("api/notes")]
[Authorize]
public sealed class NotesController : ControllerBase
{
    private readonly INoteService _noteService;

    public NotesController(
        INoteService noteService)
    {
        _noteService = noteService;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<NoteResponse>>> Create(
        CreateNoteRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _noteService.CreateAsync(
                request,
                cancellationToken);

        return Created(
            $"/api/notes/{result.Id}",
            ApiResponse<NoteResponse>.Success(
                result,
                "Note created successfully."));
    }

    [HttpGet]
    public async Task<ActionResult> GetAll(
        [FromQuery] NoteQuery query,
        CancellationToken cancellationToken)
    {
        var result =
            await _noteService.GetAllAsync(
                query,
                cancellationToken);

        return Ok(
            new
            {
                data = result.Items,
                pagination = new
                {
                    page = result.Page,
                    pageSize = result.PageSize,
                    totalItems = result.TotalItems,
                    totalPages = result.TotalPages
                }
            });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<NoteResponse>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result =
            await _noteService.GetByIdAsync(
                id,
                cancellationToken);

        return Ok(
            ApiResponse<NoteResponse>.Success(
                result,
                "Note retrieved successfully."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<NoteResponse>>> Update(
        Guid id,
        UpdateNoteRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _noteService.UpdateAsync(
                id,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<NoteResponse>.Success(
                result,
                "Note updated successfully."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _noteService.DeleteAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}