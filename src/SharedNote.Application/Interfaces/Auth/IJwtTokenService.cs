using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Auth;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user);

    int AccessTokenExpirationMinutes { get; }
}