using SharedNote.Application.Authorization;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Authorization;

public interface INoteAccessService
{
    Task<NoteAccessResult> CheckAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task EnsureReadAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task EnsureCommentAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task EnsureEditAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task EnsureManageAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);
}