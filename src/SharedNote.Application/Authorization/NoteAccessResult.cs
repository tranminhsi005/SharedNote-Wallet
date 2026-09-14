using SharedNote.Domain.Enums;

namespace SharedNote.Application.Authorization;

public sealed class NoteAccessResult
{
    public bool IsOwner { get; init; }

    public bool HasAccess { get; init; }

    public NotePermission? Permission { get; init; }

    public bool CanRead { get; init; }

    public bool CanComment { get; init; }

    public bool CanEdit { get; init; }

    public bool CanManage { get; init; }
}