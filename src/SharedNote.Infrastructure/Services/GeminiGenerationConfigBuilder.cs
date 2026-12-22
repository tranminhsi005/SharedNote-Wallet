using Microsoft.Extensions.Configuration;

namespace SharedNote.Infrastructure.Services;

internal static class GeminiGenerationConfigBuilder
{
    public const string DefaultModel = "gemini-3.5-flash";
    public const string DefaultThinkingLevel = "minimal";

    public static string ResolveModel(IConfiguration configuration)
    {
        var configured = configuration["AI:Model"]?.Trim();
        return string.IsNullOrWhiteSpace(configured) ? DefaultModel : configured;
    }

    public static object Build(
        string model,
        string? configuredThinkingLevel,
        double temperature,
        string? responseMimeType = null)
    {
        var config = new Dictionary<string, object?>
        {
            ["temperature"] = temperature
        };

        if (!string.IsNullOrWhiteSpace(responseMimeType))
            config["responseMimeType"] = responseMimeType;

        var thinkingConfig = BuildThinkingConfig(model, configuredThinkingLevel);
        if (thinkingConfig is not null)
            config["thinkingConfig"] = thinkingConfig;

        return config;
    }

    private static object? BuildThinkingConfig(string model, string? configuredThinkingLevel)
    {
        var normalized = (configuredThinkingLevel ?? DefaultThinkingLevel).Trim().ToLowerInvariant();
        if (normalized is "" or "default" or "auto" or "none")
            return null;

        if (model.StartsWith("gemini-2.5", StringComparison.OrdinalIgnoreCase))
        {
            var budget = normalized switch
            {
                "off" or "minimal" => 0,
                "low" => 256,
                "medium" => 1024,
                "high" => 2048,
                _ => 0
            };
            return new { thinkingBudget = budget };
        }

        if (model.StartsWith("gemini-3", StringComparison.OrdinalIgnoreCase))
        {
            var level = normalized switch
            {
                "off" or "minimal" => "MINIMAL",
                "low" => "LOW",
                "medium" => "MEDIUM",
                "high" => "HIGH",
                _ => "MINIMAL"
            };
            return new { thinkingLevel = level };
        }

        if (model.StartsWith("gemini-4", StringComparison.OrdinalIgnoreCase))
        {
            var supportsMinimal = model.Contains("helium", StringComparison.OrdinalIgnoreCase);
            var level = normalized switch
            {
                "off" or "minimal" => supportsMinimal ? "MINIMAL" : "LOW",
                "low" => "LOW",
                "medium" => "MEDIUM",
                "high" => "HIGH",
                _ => supportsMinimal ? "MINIMAL" : "LOW"
            };
            return new { thinkingLevel = level };
        }

        return null;
    }
}
