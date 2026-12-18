using System.Text.Json;
using SharedNote.Application.DTOs.Ai;

namespace SharedNote.Application.Interfaces.Services;

/// <summary>Strictly user-scoped, read-only database query service for the SH agent.</summary>
public interface IShAgentDataService
{
    Task<object> GetPageSnapshotAsync(
        Guid currentUserId,
        ShAgentPageContext? pageContext,
        CancellationToken cancellationToken = default);

    Task<object> ExecuteReadToolAsync(
        Guid currentUserId,
        string toolName,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken cancellationToken = default);

    Task<VoiceDraftRequest> BuildScopedVoiceDraftContextAsync(
        Guid currentUserId,
        string transcript,
        ShAgentPageContext? pageContext,
        string? clientNowIso,
        CancellationToken cancellationToken = default);

    Task<ShAgentTargetValidationResult> ValidateOwnedOrAccessibleTargetAsync(
        Guid currentUserId,
        string intent,
        VoiceDraftPayload draft,
        ShAgentPageContext? pageContext,
        CancellationToken cancellationToken = default);
}

public sealed class ShAgentTargetValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    public string? TargetLabel { get; init; }
    public bool NeedsSelection { get; init; }
    public string? MissingTargetKind { get; init; }
    public List<ShAgentChoiceOption> AvailableChoices { get; init; } = [];
}
