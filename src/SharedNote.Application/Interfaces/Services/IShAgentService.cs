using SharedNote.Application.DTOs.Ai;

namespace SharedNote.Application.Interfaces.Services;

/// <summary>Conversational and voice assistant service for SH (grounded read + draft/navigate only).</summary>
public interface IShAgentService
{
    Task<ShAgentChatResponse> ChatAsync(
        Guid currentUserId,
        ShAgentChatRequest request,
        CancellationToken cancellationToken = default);
}
