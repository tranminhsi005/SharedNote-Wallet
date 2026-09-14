using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Sharing;

public sealed class ShareNoteRequest
{
    public string UsernameOrEmail { get; init; } = string.Empty;

    public NotePermission Permission { get; init; } = NotePermission.Viewer;
}