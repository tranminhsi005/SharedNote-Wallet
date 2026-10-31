using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using SharedNote.Application.Interfaces;

namespace SharedNote.Infrastructure.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    public SmtpEmailSender(IConfiguration configuration) => _configuration = configuration;

    public async Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var section = _configuration.GetSection("Email");
        var host = section["SmtpHost"] ?? "smtp.gmail.com";
        var port = int.TryParse(section["SmtpPort"], out var parsedPort) ? parsedPort : 587;
        var username = section["Username"] ?? "sharednotewallets@gmail.com";
        var password = section["AppPassword"];
        if (string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("Email:AppPassword chưa được cấu hình.");
        using var client = new SmtpClient(host, port) { EnableSsl = true, Timeout = 15000, Credentials = new NetworkCredential(username, password) };
        using var message = new MailMessage(username, recipient, subject, htmlBody) { IsBodyHtml = true };
        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
    }
}
