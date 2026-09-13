using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SharedNote.Application.Interfaces.Auth;
using SharedNote.Infrastructure.Authentication;

namespace SharedNote.Infrastructure.Security;

public sealed class RefreshTokenService
    : IRefreshTokenService
{
    private readonly JwtSettings _settings;

    public RefreshTokenService(
        IOptions<JwtSettings> options)
    {
        _settings = options.Value;
    }

    public int ExpirationDays =>
        _settings.RefreshTokenExpirationDays;

    public string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(bytes);
    }

    public string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);

        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}