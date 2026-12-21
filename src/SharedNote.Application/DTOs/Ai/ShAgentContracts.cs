namespace SharedNote.Application.DTOs.Ai;

public sealed class ShAgentHistoryMessage
{
    public string Role { get; init; } = "user";
    public string Text { get; init; } = string.Empty;
}

public sealed class ShAgentPageContext
{
    public string? CurrentPath { get; init; }
    public string? CurrentSearch { get; init; }
    public string? PageTitle { get; init; }
    public string? ActiveEntityType { get; init; }
    public Guid? ActiveEntityId { get; init; }
    public string? ActiveTab { get; init; }
}

public sealed class ShAgentChatRequest
{
    public string Message { get; init; } = string.Empty;
    public string InputMode { get; init; } = "text";
    public string? ClientNowIso { get; init; }
    public ShAgentPageContext? PageContext { get; init; }
    public List<ShAgentHistoryMessage>? History { get; init; }
}

public sealed class ShAgentUiAction
{
    public string Type { get; set; } = "none";
    public string Intent { get; set; } = "chat_answer";
    public string? NavigatePath { get; set; }
    public VoiceDraftPayload? Draft { get; set; }
    public List<VoiceDraftMissingField> MissingFields { get; set; } = [];
    public string? TargetLabel { get; set; }
}

public sealed class ShAgentChoiceOption
{
    public string Id { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string ReplyText { get; init; } = string.Empty;
}

public sealed class ShAgentChatResponse
{
    public string Reply { get; init; } = string.Empty;
    public string Source { get; init; } = "gemini";
    public ShAgentUiAction Action { get; init; } = new();
    public List<ShAgentChoiceOption> Choices { get; init; } = [];
    public bool Grounded { get; init; }
    public List<string> ToolsUsed { get; init; } = [];
    public List<string> Warnings { get; init; } = [];
    public bool Refused { get; init; }
}

public sealed class ShLiveTicketRequest
{
    public string? VoiceName { get; init; }
}

public sealed class ShLiveTicketResponse
{
    public bool LiveAvailable { get; init; }
    public string? Ticket { get; init; }
    public string? Model { get; init; }
    public string? VoiceName { get; init; }
    public string? FallbackReason { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
}
