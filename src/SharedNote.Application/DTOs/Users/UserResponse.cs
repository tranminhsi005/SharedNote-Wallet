namespace SharedNote.Application.DTOs.Users;

public sealed class UserResponse
{
    public Guid Id { get; init; }

    public string Username { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string? FullName { get; init; }

    public string? AvatarUrl { get; init; }

    public DateOnly? DateOfBirth { get; init; }

    public int? Age { get; init; }

    public string? Address { get; init; }

    public DateTime CreatedAt { get; init; }
}