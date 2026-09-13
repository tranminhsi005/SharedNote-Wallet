using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Auth;
using SharedNote.Application.Services.Auth;

namespace SharedNote.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(
        IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _authService.RegisterAsync(
                request,
                cancellationToken);

        return Created(
            string.Empty,
            ApiResponse<AuthResponse>.Success(
                result,
                "Registration successful."));
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _authService.LoginAsync(
                request,
                cancellationToken);

        return Ok(
            ApiResponse<AuthResponse>.Success(
                result,
                "Login successful."));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await _authService.RefreshAsync(
                request,
                cancellationToken);

        return Ok(
            ApiResponse<AuthResponse>.Success(
                result,
                "Token refreshed successfully."));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.LogoutAsync(
            request,
            cancellationToken);

        return NoContent();
    }
}