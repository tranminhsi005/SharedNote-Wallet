using System.Collections.Concurrent;
using System.Security.Cryptography;
using SharedNote.Application.Interfaces;

namespace SharedNote.Application.Services.Auth;

public sealed class EmailVerificationService : IEmailVerificationService
{
    private sealed record PendingCode(string Code, DateTime ExpiresAt, bool Verified);
    private readonly ConcurrentDictionary<string, PendingCode> _codes = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _verifiedEmails = new(StringComparer.OrdinalIgnoreCase);
    private readonly IEmailSender _emailSender;

    public EmailVerificationService(IEmailSender emailSender) => _emailSender = emailSender;

    public async Task SendCodeAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        _codes[normalized] = new PendingCode(code, DateTime.UtcNow.AddMinutes(10), false);
        await _emailSender.SendAsync(normalized, "Mã xác thực SharedNote", $"<p>Mã xác thực email của bạn là:</p><h2>{code}</h2><p>Mã có hiệu lực trong 10 phút.</p>", cancellationToken);
    }

    public bool VerifyCode(string email, string code)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (!_codes.TryGetValue(normalized, out var pending) || pending.ExpiresAt < DateTime.UtcNow || pending.Code != code.Trim()) return false;
        _codes[normalized] = pending with { Verified = true };
        _verifiedEmails[normalized] = 0;
        return true;
    }

    public bool IsVerified(string email) => _codes.TryGetValue(email.Trim().ToLowerInvariant(), out var pending) && pending.Verified && pending.ExpiresAt >= DateTime.UtcNow;
    public bool IsVerifiedEmail(string email) => _verifiedEmails.ContainsKey(email.Trim().ToLowerInvariant());
    public void Consume(string email) => _codes.TryRemove(email.Trim().ToLowerInvariant(), out _);
}
