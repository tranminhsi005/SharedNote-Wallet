using System.Net.WebSockets;
using SharedNote.Application.DTOs.Ai;

namespace SharedNote.Application.Interfaces.Services;

public sealed record ShLiveTicketPayload(
    Guid UserId,
    string VoiceName,
    DateTimeOffset ExpiresAt);

/// <summary>Manages one-time live session tickets and bidirectional Gemini Live WebSocket sessions for SH.</summary>
public interface IShLiveSessionService
{
    ShLiveTicketResponse IssueTicket(Guid currentUserId, string? requestedVoiceName = null);

    bool TryConsumeTicket(string ticket, out ShLiveTicketPayload payload);

    Task RunSessionAsync(
        WebSocket clientSocket,
        Guid currentUserId,
        string voiceName,
        CancellationToken cancellationToken = default);
}
