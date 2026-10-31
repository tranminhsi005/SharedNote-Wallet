namespace SharedNote.Application.Services.Auth;

public interface IEmailVerificationService
{
    Task SendCodeAsync(string email, CancellationToken cancellationToken = default);
    bool VerifyCode(string email, string code);
    bool IsVerified(string email);
    bool IsVerifiedEmail(string email);
    void Consume(string email);
}
