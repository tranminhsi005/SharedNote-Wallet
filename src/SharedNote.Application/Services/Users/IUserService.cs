using SharedNote.Application.DTOs.Users;

namespace SharedNote.Application.Services.Users;

public interface IUserService
{
    Task<UserResponse> GetMeAsync(
        CancellationToken cancellationToken = default);

    Task<UserResponse> UpdateMeAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);
}