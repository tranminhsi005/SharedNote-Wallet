using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Users;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Auth;
using SharedNote.Application.Interfaces.Repositories;

namespace SharedNote.Application.Services.Users;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public UserService(
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserResponse> GetMeAsync(
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentUserAsync(
            cancellationToken);

        return MapToResponse(user);
    }

    public async Task<UserResponse> UpdateMeAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentUserAsync(
            cancellationToken);

        user.UpdateProfile(
            NormalizeNullable(request.FullName),
            NormalizeNullable(request.AvatarUrl),
            request.DateOfBirth,
            NormalizeNullable(request.Address));

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(user);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentUserAsync(
            cancellationToken);

        if (!_passwordHasher.VerifyPassword(
                request.CurrentPassword,
                user.PasswordHash))
        {
            throw new UnauthorizedException(
                "Current password is incorrect.");
        }

        var newPasswordHash =
            _passwordHasher.HashPassword(
                request.NewPassword);

        user.UpdatePassword(newPasswordHash);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<Domain.Entities.User>
        GetCurrentUserAsync(
            CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedException(
                "Authentication is required.");
        }

        var userId = _currentUserService.UserId;

        if (!userId.HasValue)
        {
            throw new UnauthorizedException(
                "Authentication is invalid.");
        }

        var user =
            await _userRepository.GetByIdAsync(
                userId.Value,
                cancellationToken);

        if (user is null)
        {
            throw new NotFoundException(
                "User account was not found.");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedException(
                "User account is inactive.");
        }

        return user;
    }

    private static UserResponse MapToResponse(
        Domain.Entities.User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FullName = user.FullName,
            AvatarUrl = user.AvatarUrl,
            DateOfBirth = user.DateOfBirth,
            Age = CalculateAge(user.DateOfBirth),
            Address = user.Address,
            CreatedAt = user.CreatedAt
        };
    }

    private static int? CalculateAge(
        DateOnly? dateOfBirth)
    {
        if (!dateOfBirth.HasValue)
        {
            return null;
        }

        var today =
            DateOnly.FromDateTime(DateTime.UtcNow);

        var age =
            today.Year - dateOfBirth.Value.Year;

        if (
            today.Month < dateOfBirth.Value.Month ||
            (
                today.Month == dateOfBirth.Value.Month &&
                today.Day < dateOfBirth.Value.Day
            ))
        {
            age--;
        }

        return age < 0
            ? null
            : age;
    }

    private static string? NormalizeNullable(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}