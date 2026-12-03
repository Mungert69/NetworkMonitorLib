using System;
using System.Collections.Generic;
using System.Linq;

namespace NetworkMonitor.Objects.Byok;

/// <summary>
/// Allow-listed OpenAI-compatible providers supported by the BYOK MVP.
/// Only URLs from this catalog are accepted by the backend and the LLM worker.
/// </summary>
public sealed record ByokProviderDefinition(
    string Id,
    string Label,
    string ChatCompletionsUrl,
    string DefaultModel,
    bool RequiresApiKey,
    string DocsUrl,
    bool SupportsStructuredTools = true,
    bool SupportsReasoningEffort = true,
    bool SupportsTemperature = true,
    bool SupportsTopP = true);

public static class ByokProviderCatalog
{
    public const string ByokRunnerType = "ByokLLM";

    private static readonly ByokProviderDefinition[] Providers =
    {
        new(
            "openai",
            "OpenAI",
            "https://api.openai.com/v1/chat/completions",
            "gpt-6-luna",
            true,
            "https://platform.openai.com/api-keys"),
        new(
            "anthropic",
            "Anthropic Claude",
            "https://api.anthropic.com/v1/chat/completions",
            "claude-sonnet-5-5",
            true,
            "https://platform.claude.com/settings/keys",
            SupportsReasoningEffort: false,
            SupportsTemperature: false,
            SupportsTopP: false),
        new(
            "openrouter",
            "OpenRouter",
            "https://openrouter.ai/api/v1/chat/completions",
            "openai/gpt-6-luna",
            true,
            "https://openrouter.ai/keys"),
        new(
            "novita",
            "Novita AI",
            "https://api.novita.ai/openai/v1/chat/completions",
            "deepseek/deepseek-v4.1-flash",
            true,
            "https://novita.ai/settings/key-management"),
        new(
            "groq",
            "Groq",
            "https://api.groq.com/openai/v1/chat/completions",
            "openai/gpt-oss-20b",
            true,
            "https://console.groq.com/keys"),
        new(
            "deepseek",
            "DeepSeek",
            "https://api.deepseek.com/v1/chat/completions",
            "deepseek-flash",
            true,
            "https://platform.deepseek.com/api_keys"),
        new(
            "mistral",
            "Mistral",
            "https://api.mistral.ai/v1/chat/completions",
            "mistral-large-4",
            true,
            "https://console.mistral.ai/api-keys"),
        new(
            "together",
            "Together AI",
            "https://api.together.xyz/v1/chat/completions",
            "Qwen/Qwen3.8-Flash",
            true,
            "https://api.together.ai/settings/api-keys"),
        new(
            "xai",
            "xAI",
            "https://api.x.ai/v1/chat/completions",
            "grok-4.7",
            true,
            "https://console.x.ai/"),
        new(
            "google",
            "Google Gemini",
            "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions",
            "gemini-4-hydrogen",
            true,
            "https://aistudio.google.com/app/apikey"),
    };

    private static readonly IReadOnlyDictionary<string, ByokProviderDefinition> ById =
        Providers.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<ByokProviderDefinition> All => Providers;

    public static bool TryGet(string? providerId, out ByokProviderDefinition provider)
    {
        provider = default!;
        if (string.IsNullOrWhiteSpace(providerId)) return false;
        var trimmed = providerId.Trim();
        if (trimmed.Length > 50) return false;
        return ById.TryGetValue(trimmed, out provider!);
    }

    public static ByokProviderDefinition Get(string providerId)
    {
        if (!TryGet(providerId, out var provider))
        {
            throw new ArgumentException("Unsupported BYOK provider.", nameof(providerId));
        }
        return provider;
    }

    /// <summary>
    /// True when the URL exactly matches one of the allow-listed provider endpoints.
    /// This intentionally does not accept arbitrary user-supplied URLs.
    /// </summary>
    public static bool IsAllowedChatCompletionsUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var trimmed = url.Trim().TrimEnd('/');
        return Providers.Any(p =>
            string.Equals(p.ChatCompletionsUrl.TrimEnd('/'), trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static ByokProviderDefinition? FindByUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var trimmed = url.Trim().TrimEnd('/');
        return Providers.FirstOrDefault(p =>
            string.Equals(p.ChatCompletionsUrl.TrimEnd('/'), trimmed, StringComparison.OrdinalIgnoreCase));
    }
}
