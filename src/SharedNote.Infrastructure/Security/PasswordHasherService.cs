using Microsoft.AspNetCore.Identity;
using SharedNote.Application.Interfaces.Auth;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Security;

public sealed class PasswordHasherService : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher;

    public PasswordHasherService()
    {
        _hasher = new PasswordHasher<User>();
    }

    public string HashPassword(string password)
    {
        return _hasher.HashPassword(
            null!,
            password);
    }

    public bool VerifyPassword(
        string password,
        string passwordHash)
    {
        var result = _hasher.VerifyHashedPassword(
            null!,
            passwordHash,
            password);

        return result == PasswordVerificationResult.Success ||
               result == PasswordVerificationResult.SuccessRehashNeeded;
    }
}