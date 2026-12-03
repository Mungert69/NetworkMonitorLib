using System.Linq;
using NetworkMonitor.Objects.Byok;
using Xunit;

namespace NetworkMonitor.Objects.Tests;

public class ByokProviderCatalogTests
{
    [Fact]
    public void Catalog_AllProvidersAreRemoteAndRequireApiKeys()
    {
        Assert.NotEmpty(ByokProviderCatalog.All);
        Assert.All(ByokProviderCatalog.All, provider =>
        {
            Assert.True(provider.RequiresApiKey, $"{provider.Id} must require an API key.");
            Assert.StartsWith("https://", provider.ChatCompletionsUrl);
            Assert.False(string.IsNullOrWhiteSpace(provider.DefaultModel));
        });

        Assert.DoesNotContain(ByokProviderCatalog.All, provider => provider.Id is "ollama" or "lmstudio");
    }

    [Fact]
    public void Catalog_IncludesAnthropicOpenAiCompatibilityEndpoint()
    {
        var provider = ByokProviderCatalog.Get("anthropic");

        Assert.Equal("https://api.anthropic.com/v1/chat/completions", provider.ChatCompletionsUrl);
        Assert.Equal("claude-sonnet-5-5", provider.DefaultModel);
        Assert.True(provider.RequiresApiKey);
        Assert.True(provider.SupportsStructuredTools);
        Assert.False(provider.SupportsReasoningEffort);
        Assert.False(provider.SupportsTemperature);
        Assert.False(provider.SupportsTopP);
    }

    [Fact]
    public void Catalog_DefaultsUseCurrentProviderModels()
    {
        Assert.Equal("gpt-6-luna", ByokProviderCatalog.Get("openai").DefaultModel);
        Assert.Equal("openai/gpt-6-luna", ByokProviderCatalog.Get("openrouter").DefaultModel);
        Assert.Equal("deepseek/deepseek-v4.1-flash", ByokProviderCatalog.Get("novita").DefaultModel);
        Assert.Equal("openai/gpt-oss-20b", ByokProviderCatalog.Get("groq").DefaultModel);
        Assert.Equal("deepseek-flash", ByokProviderCatalog.Get("deepseek").DefaultModel);
        Assert.Equal("mistral-large-4", ByokProviderCatalog.Get("mistral").DefaultModel);
        Assert.Equal("Qwen/Qwen3.8-Flash", ByokProviderCatalog.Get("together").DefaultModel);
        Assert.Equal("grok-4.7", ByokProviderCatalog.Get("xai").DefaultModel);
        Assert.Equal("gemini-4-hydrogen", ByokProviderCatalog.Get("google").DefaultModel);
    }
}
