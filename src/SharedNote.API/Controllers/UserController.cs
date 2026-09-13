using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Users;
using SharedNote.Application.Services.Users;

namespace SharedNote.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(
        IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<UserResponse>>> GetMe(
        CancellationToken cancellationToken)
    {
        var result =
            await _userService.GetMeAsync(
                cancellationToken);

        return Ok(
            ApiResponse<UserResponse>.Success(
                result,
                "User profile retrieved successfully."));
    }

    [HttpPut("me")]
    public async Task<ActionResult<ApiResponse<UserResponse>>> UpdateMe(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _userService.UpdateMeAsync(
                request,
                cancellationToken);

        return Ok(
            ApiResponse<UserResponse>.Success(
                result,
                "User profile updated successfully."));
    }

    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _userService.ChangePasswordAsync(
            request,
            cancellationToken);

        return NoContent();
    }
}