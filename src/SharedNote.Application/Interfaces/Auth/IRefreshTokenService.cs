namespace SharedNote.Application.Interfaces.Auth;

public interface IRefreshTokenService
{
    string GenerateToken();

    string HashToken(string token);

    int ExpirationDays { get; }
}