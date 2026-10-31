namespace SharedNote.Application.DTOs.Notes;

public sealed class NoteQuery
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public string? Search { get; init; }

    public bool? IsPinned { get; init; }

    public bool? IsExpired { get; init; }

    public string SortBy { get; init; } = "updatedAt";

    public string SortDirection { get; init; } = "desc";
}
