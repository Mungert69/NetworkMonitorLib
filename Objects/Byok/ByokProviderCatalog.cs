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
    bool IsLocal,
    string DocsUrl,
    bool SupportsStructuredTools = true);

public static class ByokProviderCatalog
{
    public const string ByokRunnerType = "ByokLLM";

    private static readonly ByokProviderDefinition[] Providers =
    {
        new(
            "openai",
            "OpenAI",
            "https://api.openai.com/v1/chat/completions",
            "gpt-4o-mini",
            true,
            false,
            "https://platform.openai.com/api-keys"),
        new(
            "openrouter",
            "OpenRouter",
            "https://openrouter.ai/api/v1/chat/completions",
            "openai/gpt-4o-mini",
            true,
            false,
            "https://openrouter.ai/keys"),
        new(
            "groq",
            "Groq",
            "https://api.groq.com/openai/v1/chat/completions",
            "llama-3.3-70b-versatile",
            true,
            false,
            "https://console.groq.com/keys"),
        new(
            "deepseek",
            "DeepSeek",
            "https://api.deepseek.com/v1/chat/completions",
            "deepseek-chat",
            true,
            false,
            "https://platform.deepseek.com/api_keys"),
        new(
            "mistral",
            "Mistral",
            "https://api.mistral.ai/v1/chat/completions",
            "mistral-large-latest",
            true,
            false,
            "https://console.mistral.ai/api-keys"),
        new(
            "together",
            "Together AI",
            "https://api.together.xyz/v1/chat/completions",
            "meta-llama/Llama-3.3-70B-Instruct-Turbo",
            true,
            false,
            "https://api.together.ai/settings/api-keys"),
        new(
            "xai",
            "xAI",
            "https://api.x.ai/v1/chat/completions",
            "grok-2-latest",
            true,
            false,
            "https://console.x.ai/"),
        new(
            "google",
            "Google Gemini",
            "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions",
            "gemini-2.0-flash",
            true,
            false,
            "https://aistudio.google.com/app/apikey"),
        new(
            "ollama",
            "Ollama (local)",
            "http://localhost:11434/v1/chat/completions",
            "llama3.1",
            false,
            true,
            "https://ollama.com/"),
        new(
            "lmstudio",
            "LM Studio (local)",
            "http://localhost:1234/v1/chat/completions",
            "local-model",
            false,
            true,
            "https://lmstudio.ai/"),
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
