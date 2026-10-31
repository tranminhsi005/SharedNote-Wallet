using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using SharedNote.Application.Interfaces;

namespace SharedNote.Infrastructure.Services;

/// <summary>Sends transactional email through Brevo's HTTPS API.</summary>
public sealed class BrevoEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public BrevoEmailSender(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["Email:ApiKey"];
        var fromEmail = _configuration["Email:FromEmail"];
        var fromName = _configuration["Email:FromName"] ?? "SharedNote";

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Email:ApiKey chưa được cấu hình.");

        if (string.IsNullOrWhiteSpace(fromEmail))
            throw new InvalidOperationException("Email:FromEmail chưa được cấu hình.");

        using var request = new HttpRequestMessage(HttpMethod.Post, "v3/smtp/email");
        request.Headers.Add("api-key", apiKey);
        request.Content = JsonContent.Create(new
        {
            sender = new { email = fromEmail, name = fromName },
            to = new[] { new { email = recipient } },
            subject,
            htmlContent = htmlBody
        });

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.IsSuccessStatusCode)
            return;

        var details = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException(
            $"Brevo gửi email thất bại ({(int)response.StatusCode}): {details}");
    }
}
