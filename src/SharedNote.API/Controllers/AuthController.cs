using Microsoft.AspNetCore.Mvc;
using System.Net;
using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Auth;
using SharedNote.Application.Services.Auth;

namespace SharedNote.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IEmailVerificationService _emailVerificationService;

    public AuthController(
        IAuthService authService,
        IEmailVerificationService emailVerificationService)
    {
        _authService = authService;
        _emailVerificationService = emailVerificationService;
    }

    [HttpPost("email-verification/send")]
    public async Task<IActionResult> SendEmailVerification(SendEmailVerificationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _emailVerificationService.SendCodeAsync(request.Email, cancellationToken);
            return Ok(ApiResponse<object>.Success(new { }, "Verification code sent."));
        }
        catch (HttpRequestException exception)
        {
            return StatusCode(
                (int)HttpStatusCode.ServiceUnavailable,
                new { message = "Brevo không thể gửi OTP lúc này. Vui lòng thử lại sau.", detail = exception.Message });
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("Email:ApiKey", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("Email:FromEmail", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(
                (int)HttpStatusCode.ServiceUnavailable,
                new { message = "Backend chưa cấu hình Brevo email trên Render." });
        }
    }

    [HttpPost("email-verification/verify")]
    public IActionResult VerifyEmail(VerifyEmailRequest request)
    {
        if (!_emailVerificationService.VerifyCode(request.Email, request.Code)) return BadRequest(new { message = "OTP không đúng hoặc đã hết hạn." });
        return Ok(ApiResponse<object>.Success(new { verified = true }, "Email verified."));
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
