using System;
using System.Text.Json;
using NetworkMonitor.Objects.Byok;
using NetworkMonitor.Objects.Repository;
using Xunit;

namespace NetworkMonitor.Objects.ServiceMessage.Tests;

public class ByokTransportTests
{
    [Fact]
    public void SourceGeneratedTransportPreservesByokCiphertext()
    {
        var byok = new ByokLlmConfig
        {
            Provider = "openai",
            Model = "gpt-6-luna",
            ChatCompletionsUrl = "https://api.openai.com/v1/chat/completions",
            EncryptedApiKey = "ciphertext-value",
            ReasoningEffort = "high",
            Temperature = 0.4,
            TopP = 0.8,
            ConfigVersion = 3
        };
        var message = new LLMServiceObj
        {
            RequestSessionId = "req-byok",
            LLMRunnerType = "ByokLLM",
            Byok = byok
        };

        var wire = JsonSerializer.Serialize(
            new CloudEvent
            {
                id = "test-event",
                type = nameof(LLMServiceObj),
                source = "test-service",
                time = DateTime.UnixEpoch,
                data = message
            },
            typeof(CloudEvent),
            SourceGenerationContext.Default);

        using var document = JsonDocument.Parse(wire);
        var roundTrip = (LLMServiceObj?)JsonSerializer.Deserialize(
            document.RootElement.GetProperty("data").GetRawText(),
            typeof(LLMServiceObj),
            SourceGenerationContext.Default);

        Assert.NotNull(roundTrip);
        Assert.NotNull(roundTrip!.Byok);
        Assert.Equal("ciphertext-value", roundTrip.Byok!.EncryptedApiKey);
        Assert.Equal("high", roundTrip.Byok.ReasoningEffort);
        Assert.Equal(0.4, roundTrip.Byok.Temperature);
        Assert.Equal(0.8, roundTrip.Byok.TopP);
        Assert.Equal(3, roundTrip.Byok.ConfigVersion);
    }

    [Fact]
    public void NullByokIsOmittedFromWire()
    {
        var message = new LLMServiceObj
        {
            RequestSessionId = "req-turbo",
            LLMRunnerType = "TurboLLM"
        };

        var json = JsonSerializer.Serialize(message, typeof(LLMServiceObj), SourceGenerationContext.Default);

        Assert.DoesNotContain("Byok", json);
    }
}
