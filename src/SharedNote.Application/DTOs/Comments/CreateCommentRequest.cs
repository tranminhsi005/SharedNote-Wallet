namespace SharedNote.Application.DTOs.Comments;

public sealed class CreateCommentRequest
{
    public string Content { get; init; } = string.Empty;
}