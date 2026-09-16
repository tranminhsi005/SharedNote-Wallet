namespace SharedNote.Application.DTOs.Comments;

public sealed class UpdateCommentRequest
{
    public string Content { get; init; } = string.Empty;
}