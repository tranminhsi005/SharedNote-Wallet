using SharedNote.Application.DTOs.Sharing;

namespace SharedNote.Application.Services.Sharing;

public interface ISharingService
{
    Task<SharedUserResponse> ShareAsync(
        Guid noteId,
        ShareNoteRequest request,
        CancellationToken cancellationToken = default);

    Task<List<SharedUserResponse>> GetSharesAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task<SharedUserResponse> ChangePermissionAsync(
        Guid noteId,
        Guid userId,
        SharedNote.Domain.Enums.NotePermission permission,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken = default);
}