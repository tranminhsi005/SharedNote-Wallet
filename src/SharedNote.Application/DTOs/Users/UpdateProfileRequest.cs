namespace SharedNote.Application.DTOs.Users;

public sealed class UpdateProfileRequest
{
    public string? FullName { get; init; }

    public string? AvatarUrl { get; init; }

    public DateOnly? DateOfBirth { get; init; }

    public string? Address { get; init; }
}