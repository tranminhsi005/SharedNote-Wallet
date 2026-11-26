using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Auth;
using SharedNote.Application.Interfaces.Auth;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Services.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IEmailVerificationService _emailVerificationService;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IEmailVerificationService emailVerificationService)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _emailVerificationService = emailVerificationService;
    }

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (!_emailVerificationService.IsVerified(email))
            throw new ConflictException("Email chưa được xác thực bằng OTP.");

        if (await _userRepository.ExistsByUsernameAsync(
                username,
                cancellationToken))
        {
            throw new ConflictException(
                "Username is already registered.");
        }

        if (await _userRepository.ExistsByEmailAsync(
                email,
                cancellationToken))
        {
            throw new ConflictException(
                "Email is already registered.");
        }

        var passwordHash =
            _passwordHasher.HashPassword(request.Password);

        var user = new User(
            username,
            email,
            passwordHash);

        await _userRepository.AddAsync(
            user,
            cancellationToken);

        var accessToken =
            _jwtTokenService.GenerateAccessToken(user);

        var refreshToken =
            _refreshTokenService.GenerateToken();

        var refreshTokenHash =
            _refreshTokenService.HashToken(refreshToken);

        var refreshTokenEntity =
            new RefreshToken(
                user.Id,
                refreshTokenHash,
                DateTime.UtcNow.AddDays(_refreshTokenService.ExpirationDays));

        await _refreshTokenRepository.AddAsync(
            refreshTokenEntity,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        _emailVerificationService.Consume(email);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(
                _jwtTokenService.AccessTokenExpirationMinutes)
        };
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var usernameOrEmail =
            request.UsernameOrEmail.Trim();

        var user =
            await _userRepository.GetByUsernameOrEmailAsync(
                usernameOrEmail,
                cancellationToken);

        if (user is null ||
            !user.IsActive ||
            !_passwordHasher.VerifyPassword(
                request.Password,
                user.PasswordHash))
        {
            throw new UnauthorizedException(
                "Invalid username/email or password.");
        }

        var accessToken =
            _jwtTokenService.GenerateAccessToken(user);

        var refreshToken =
            _refreshTokenService.GenerateToken();

        var refreshTokenHash =
            _refreshTokenService.HashToken(refreshToken);

        var refreshTokenEntity =
            new RefreshToken(
                user.Id,
                refreshTokenHash,
                DateTime.UtcNow.AddDays(
                _refreshTokenService.ExpirationDays));

        await _refreshTokenRepository.AddAsync(
            refreshTokenEntity,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(
                _jwtTokenService.AccessTokenExpirationMinutes)
        };
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !user.IsActive || !_emailVerificationService.VerifyCode(email, request.Code))
            throw new UnauthorizedException("Email hoặc OTP không hợp lệ.");

        user.UpdatePassword(_passwordHasher.HashPassword(request.NewPassword));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _emailVerificationService.Consume(email);
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var tokenHash =
            _refreshTokenService.HashToken(
                request.RefreshToken);

        var existingToken =
            await _refreshTokenRepository.GetByTokenHashAsync(
                tokenHash,
                cancellationToken);

        if (existingToken is null ||
            !existingToken.IsActive())
        {
            throw new UnauthorizedException(
                "Invalid or expired refresh token.");
        }

        var user =
            await _userRepository.GetByIdAsync(
                existingToken.UserId,
                cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException(
                "User account is unavailable.");
        }

        var newRefreshToken =
            _refreshTokenService.GenerateToken();

        var newRefreshTokenHash =
            _refreshTokenService.HashToken(
                newRefreshToken);

        var newRefreshTokenEntity =
            new RefreshToken(
                user.Id,
                newRefreshTokenHash,
                DateTime.UtcNow.AddDays(
                _refreshTokenService.ExpirationDays));

        await _refreshTokenRepository.AddAsync(
            newRefreshTokenEntity,
            cancellationToken);

        existingToken.Replace(
            newRefreshTokenEntity.Id);

        var accessToken =
            _jwtTokenService.GenerateAccessToken(user);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(
                _jwtTokenService.AccessTokenExpirationMinutes)
        };
    }

    public async Task LogoutAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var tokenHash =
            _refreshTokenService.HashToken(
                request.RefreshToken);

        var refreshToken =
            await _refreshTokenRepository.GetByTokenHashAsync(
                tokenHash,
                cancellationToken);

        if (refreshToken is null)
        {
            return;
        }

        refreshToken.Revoke();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
}
