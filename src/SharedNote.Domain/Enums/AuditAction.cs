namespace SharedNote.Domain.Enums;

public enum AuditAction
{
    NoteCreated = 1,
    NoteUpdated = 2,
    NoteDeleted = 3,
    NoteRestored = 4,
    NoteShared = 5,
    PermissionChanged = 6,
    ShareRevoked = 7,
    TodoCreated = 8,
    TodoCompleted = 9,
    CommentCreated = 10,
    VersionRestored = 11
}