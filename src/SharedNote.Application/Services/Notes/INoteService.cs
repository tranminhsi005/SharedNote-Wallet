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

    Task<List<TrashNoteResponse>> GetTrashAsync(
        CancellationToken cancellationToken = default);

    Task RestoreAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task PermanentDeleteAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task PinAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task UnpinAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task ArchiveAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task UnarchiveAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);
}