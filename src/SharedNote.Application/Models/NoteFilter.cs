namespace SharedNote.Application.Models.Notes;

public sealed class NoteFilter
{
    public Guid OwnerId { get; init; }

    public string? Search { get; init; }

    public bool? IsPinned { get; init; }

    public bool? IsArchived { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public string SortBy { get; init; } = "updatedAt";

    public string SortDirection { get; init; } = "desc";
}