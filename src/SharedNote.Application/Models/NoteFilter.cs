namespace SharedNote.Application.Models;

public sealed class NoteFilter
{
    public Guid OwnerId { get; init; }

    public Guid UserId { get; init; }

    public bool IncludeShared { get; init; }

    public string? Search { get; init; }

    public bool? IsPinned { get; init; }

    public bool? IsExpired { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public string SortBy { get; init; } = "updatedAt";

    public string SortDirection { get; init; } = "desc";
}
