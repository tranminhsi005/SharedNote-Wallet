using SharedNote.Application.DTOs.Ai;

namespace SharedNote.Application.Interfaces.Services;

/// <summary>Parses a verbatim voice transcript into an unsubmitted UI draft.</summary>
public interface IVoiceDraftService
{
    Task<VoiceDraftResponse> ParseAsync(
        VoiceDraftRequest request,
        CancellationToken cancellationToken = default);
}
