namespace SharedNote.Domain.Enums;

public enum AuditAction
{
    CreateNote = 1,
    UpdateNote = 2,
    DeleteNote = 3,
    RestoreNote = 4,
    PermanentDeleteNote = 5,

    ShareNote = 10,
    ChangePermission = 11,
    RevokeShare = 12,

    CreateTodo = 20,
    UpdateTodo = 21,
    DeleteTodo = 22,
    CompleteTodo = 23,
    UncompleteTodo = 24,

    CreateComment = 30,
    UpdateComment = 31,
    DeleteComment = 32
}