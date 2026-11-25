namespace SharedNote.Domain.Enums;

public enum NotificationType
{
    NoteShared = 1,
    PermissionChanged = 2,
    ShareRevoked = 3,
    CommentAdded = 4
    ,TodoDueSoon = 5
    ,TodoOverdue = 6
    ,BudgetWarning = 7
    ,BudgetExceeded = 8
}
