using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Notes;

namespace SharedNote.Application.Services.Notes;

public interface INoteService
{
    Task<NoteResponse> CreateAsync(
        CreateNoteRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResult<NoteListItemResponse>> GetAllAsync(
        NoteQuery query,
        CancellationToken cancellationToken = default);

    Task<NoteResponse> GetByIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task<NoteResponse> UpdateAsync(
        Guid noteId,
        UpdateNoteRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);
}