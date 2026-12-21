using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NetworkMonitor.Objects;
using NetworkMonitor.Utils.Helpers;
using Xunit;

namespace NetworkMonitorLib.Tests.Helpers;

public class SystemParamsHelperTests
{
    private static SystemParamsHelper CreateHelper(Dictionary<string, string?>? overrides, out string envPath)
    {
        TestUtilities.ResetGetConfigHelper();
        envPath = TestUtilities.CreateTempFile();
        var data = new Dictionary<string, string?>
        {
            { "EnvPath", envPath },
            { "LocalSystemUrl:ExternalUrl", "https://node-1" },
            { "LocalSystemUrl:IPAddress", "127.0.0.1" }
        };

        if (overrides != null)
        {
            foreach (var kvp in overrides)
            {
                data[kvp.Key] = kvp.Value;
            }
        }

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(data)
            .Build();

        return new SystemParamsHelper(config, NullLogger<SystemParamsHelper>.Instance);
    }

    [Fact]
    public void GetPingParams_UsesDefaultsWhenMissing()
    {
        var helper = CreateHelper(null, out var envPath);

        try
        {
            var pingParams = helper.GetPingParams();

            Assert.Equal(59000, pingParams.Timeout);
            Assert.Equal(4, pingParams.AlertThreshold);
            Assert.Equal(10, pingParams.HostLimit);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetPingParams_UsesConfiguredValues()
    {
        var helper = CreateHelper(new Dictionary<string, string?>
        {
            { "PingTimeOut ", "1200" },
            { "AlertThreshold ", "2" },
            { "HostLimit ", "15" }
        }, out var envPath);

        try
        {
            var pingParams = helper.GetPingParams();

            Assert.Equal(1200, pingParams.Timeout);
            Assert.Equal(2, pingParams.AlertThreshold);
            Assert.Equal(15, pingParams.HostLimit);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetAlertParams_UsesConfiguration()
    {
        var helper = CreateHelper(new Dictionary<string, string?>
        {
            { "PredictThreshold", "8" },
            { "AlertThreshold ", "3" },
            { "DisableEmails", "true" },
            { "DisablePredictEmailAlert", "true" },
            { "DisableMonitorEmailAlert", "true" },
            { "CheckAlerts", "false" }
        }, out var envPath);

        try
        {
            var alertParams = helper.GetAlertParams();

            Assert.Equal(8, alertParams.PredictThreshold);
            Assert.Equal(3, alertParams.AlertThreshold);
            Assert.True(alertParams.DisableEmails);
            Assert.True(alertParams.DisablePredictEmailAlert);
            Assert.True(alertParams.DisableMonitorEmailAlert);
            Assert.False(alertParams.CheckAlerts);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetMLParams_ReadsConfiguredValues()
    {
        var helper = CreateHelper(new Dictionary<string, string?>
        {
            { "PredictWindow", "123" },
            { "SpikeDetectionThreshold", "7" },
            { "ChangeConfidence", "55" },
            { "LlmReasoningEffort", "low" },
            { "LlmTemperature", "0.35" },
            { "LlmTopP", "0.9" },
            { "CpuUsageMonitorEnabled", "true" },
            { "CpuUsageMonitorSampleIntervalSeconds", "3" },
            { "LlmRunnerRoutingKeys:TurboLLM", "execute.mock" }
        }, out var envPath);

        try
        {
            var mlParams = helper.GetMLParams();

            Assert.Equal(123, mlParams.PredictWindow);
            Assert.Equal(7, mlParams.SpikeDetectionThreshold);
            Assert.Equal(55, mlParams.ChangeConfidence);
            Assert.Equal("low", mlParams.LlmReasoningEffort);
            Assert.Equal(0.35, mlParams.LlmTemperature);
            Assert.Equal(0.9, mlParams.LlmTopP);
            Assert.Equal("execute.mock", mlParams.LlmRunnerRoutingKeys["TurboLLM"]);
            Assert.True(mlParams.CpuUsageMonitorEnabled);
            Assert.Equal(3, mlParams.CpuUsageMonitorSampleIntervalSeconds);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetMLParams_AddsByokRoutingKeyFromHugLLM()
    {
        var helper = CreateHelper(new Dictionary<string, string?>
        {
            { "LlmRunnerRoutingKeys:TurboLLM", "execute.turbo" },
            { "LlmRunnerRoutingKeys:HugLLM", "execute.hug" }
        }, out var envPath);

        try
        {
            var mlParams = helper.GetMLParams();

            Assert.Equal("execute.hug", mlParams.LlmRunnerRoutingKeys["ByokLLM"]);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetMLParams_DefaultAgentLocationIsEmptyWhenNotConfigured()
    {
        var helper = CreateHelper(null, out var envPath);

        try
        {
            var mlParams = helper.GetMLParams();
            Assert.Equal("", mlParams.DefaultAgentLocation);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetMLParams_DisablesCpuUsageMonitorByDefault()
    {
        var helper = CreateHelper(null, out var envPath);

        try
        {
            var mlParams = helper.GetMLParams();

            Assert.False(mlParams.CpuUsageMonitorEnabled);
            Assert.Equal(10, mlParams.CpuUsageMonitorSampleIntervalSeconds);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetSystemParams_SetsPropertiesAndUsesEnvOverrides()
    {
        var overrides = new Dictionary<string, string?>
        {
            { "SystemUrls:0:ExternalUrl", "https://node-1" },
            { "SystemUrls:0:IPAddress", "10.0.0.1" },
            { "SystemUrls:1:ExternalUrl", "https://node-2" },
            { "SystemUrls:1:IPAddress", "10.0.0.2" },
            { "EnabledRegions:0", "Europe" },
            { "EnabledRegions:1", "America" },
            { "AudioServiceUrls:0", "https://audio" },
            { "FrontEndUrl", "https://frontend" },
            { "DefaultRegion", "Europe" },
            { "SystemEmail", "support@example.com" },
            { "MailServer", "mail.example.com" },
            { "RabbitPassword", ".env" }
        };

        var helper = CreateHelper(overrides, out var envPath);
        var originalProxy = Environment.GetEnvironmentVariable("https_proxy");
        Environment.SetEnvironmentVariable("https_proxy", "http://127.0.0.1:9");
        Environment.SetEnvironmentVariable("RabbitPassword", "secret");

        try
        {
            var systemParams = helper.GetSystemParams();

            Assert.False(systemParams.IsSingleSystem);
            Assert.Equal("secret", systemParams.ThisSystemUrl.RabbitPassword);
            Assert.Equal("support@example.com", systemParams.SystemEmail);
            Assert.Contains("Europe", systemParams.EnabledRegions);
            Assert.Equal("Europe", systemParams.DefaultRegion);
            Assert.Equal("https://frontend", systemParams.FrontEndUrl);
            Assert.Equal("mail.example.com", systemParams.MailServer);
        }
        finally
        {
            Environment.SetEnvironmentVariable("https_proxy", originalProxy);
            Environment.SetEnvironmentVariable("RabbitPassword", null);
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetSystemParams_UsesCryptoKeyRing_WhenConfigured()
    {
        var helper = CreateHelper(new Dictionary<string, string?>
        {
            { "EmailEncryptKey", "legacy-email" },
            { "LLMEncryptKey", "legacy-llm" },
            { "Crypto:Email:ActiveKid", "2026-02" },
            { "Crypto:Email:Keys:2025-11", "old-email-key" },
            { "Crypto:Email:Keys:2026-02", "new-email-key" },
            { "Crypto:LLM:ActiveKid", "2026-02" },
            { "Crypto:LLM:Keys:2025-11", "old-llm-key" },
            { "Crypto:LLM:Keys:2026-02", "new-llm-key" }
        }, out var envPath);

        try
        {
            var systemParams = helper.GetSystemParams();
            Assert.StartsWith("keyring:", systemParams.EmailEncryptKey);
            Assert.StartsWith("keyring:", systemParams.LLMEncryptKey);

            var emailPayload = JsonSerializer.Deserialize<KeyRingPayloadTest>(
                systemParams.EmailEncryptKey.Substring("keyring:".Length));
            var llmPayload = JsonSerializer.Deserialize<KeyRingPayloadTest>(
                systemParams.LLMEncryptKey.Substring("keyring:".Length));

            Assert.Equal("2026-02", emailPayload!.ActiveKid);
            Assert.Equal("new-email-key", emailPayload.Keys["2026-02"]);
            Assert.Equal("old-email-key", emailPayload.Keys["2025-11"]);

            Assert.Equal("2026-02", llmPayload!.ActiveKid);
            Assert.Equal("new-llm-key", llmPayload.Keys["2026-02"]);
            Assert.Equal("old-llm-key", llmPayload.Keys["2025-11"]);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetSystemParams_FallsBackToLegacyKey_WhenCryptoSectionInvalid()
    {
        var helper = CreateHelper(new Dictionary<string, string?>
        {
            { "EmailEncryptKey", "legacy-email" },
            { "Crypto:Email:ActiveKid", "2026-02" },
            { "Crypto:Email:Keys:2025-11", "old-email-key" }
        }, out var envPath);

        try
        {
            var systemParams = helper.GetSystemParams();
            Assert.Equal("legacy-email", systemParams.EmailEncryptKey);
        }
        finally
        {
            File.Delete(envPath);
        }
    }

    [Fact]
    public void GetSystemParams_UsesEnvReference_ForCryptoKeys()
    {
        Environment.SetEnvironmentVariable("EMAIL_KEY_2026_02", "env-email-key");
        var helper = CreateHelper(new Dictionary<string, string?>
        {
            { "EmailEncryptKey", "legacy-email" },
            { "Crypto:Email:ActiveKid", "2026-02" },
            { "Crypto:Email:Keys:2026-02", "env:EMAIL_KEY_2026_02" }
        }, out var envPath);

        try
        {
            var systemParams = helper.GetSystemParams();
            var emailPayload = JsonSerializer.Deserialize<KeyRingPayloadTest>(
                systemParams.EmailEncryptKey.Substring("keyring:".Length));
            Assert.Equal("env-email-key", emailPayload!.Keys["2026-02"]);
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_KEY_2026_02", null);
            File.Delete(envPath);
        }
    }

    private sealed class KeyRingPayloadTest
    {
        public string ActiveKid { get; set; } = string.Empty;
        public Dictionary<string, string> Keys { get; set; } = new();
    }
}
