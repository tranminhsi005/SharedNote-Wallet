using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Todos;
using SharedNote.Application.Services.Todos;

namespace SharedNote.API.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class TodosController : ControllerBase
{
    private readonly ITodoService _todoService;

    public TodosController(
        ITodoService todoService)
    {
        _todoService = todoService;
    }

    [HttpPost("notes/{noteId:guid}/todos")]
    public async Task<ActionResult<ApiResponse<TodoResponse>>> Create(
        Guid noteId,
        CreateTodoRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _todoService.CreateAsync(
                noteId,
                request,
                cancellationToken);

        return Created(
            $"/api/todos/{result.Id}",
            ApiResponse<TodoResponse>.Success(
                result,
                "Todo created successfully."));
    }

    [HttpGet("notes/{noteId:guid}/todos")]
    public async Task<ActionResult> GetByNoteId(
        Guid noteId,
        [FromQuery] TodoQuery query,
        CancellationToken cancellationToken)
    {
        var result =
            await _todoService.GetByNoteIdAsync(
                noteId,
                query,
                cancellationToken);

        return Ok(
            new
            {
                data = result
            });
    }

    [HttpGet("todos/{id:guid}")]
    public async Task<ActionResult<ApiResponse<TodoResponse>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result =
            await _todoService.GetByIdAsync(
                id,
                cancellationToken);

        return Ok(
            ApiResponse<TodoResponse>.Success(
                result,
                "Todo retrieved successfully."));
    }

    [HttpGet("todos/calendar")]
    public async Task<ActionResult> GetCalendar(
        [FromQuery] TodoQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _todoService.GetCalendarAsync(query, cancellationToken);
        return Ok(new { data = result });
    }

    [HttpPut("todos/{id:guid}")]
    public async Task<ActionResult<ApiResponse<TodoResponse>>> Update(
        Guid id,
        UpdateTodoRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _todoService.UpdateAsync(
                id,
                request,
                cancellationToken);

        return Ok(
            ApiResponse<TodoResponse>.Success(
                result,
                "Todo updated successfully."));
    }

    [HttpDelete("todos/{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _todoService.DeleteAsync(
            id,
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("todos/{id:guid}/complete")]
    public async Task<IActionResult> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _todoService.CompleteAsync(
            id,
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("todos/{id:guid}/uncomplete")]
    public async Task<IActionResult> Uncomplete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _todoService.UncompleteAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}
