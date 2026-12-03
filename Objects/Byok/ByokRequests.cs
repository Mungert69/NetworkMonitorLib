using System;

namespace NetworkMonitor.Objects.Byok;

/// <summary>Provider information exposed to the settings UI. Contains no secrets.</summary>
public class ByokProviderView
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string DefaultModel { get; set; } = "";
    public bool RequiresApiKey { get; set; }
    public string DocsUrl { get; set; } = "";
    public string ChatCompletionsUrl { get; set; } = "";
    public bool SupportsStructuredTools { get; set; }
    public bool SupportsReasoningEffort { get; set; }
    public bool SupportsTemperature { get; set; }
    public bool SupportsTopP { get; set; }
}

/// <summary>Sanitized BYOK configuration returned to the browser.</summary>
public class ByokConfigView
{
    public string Provider { get; set; } = "";
    public string Model { get; set; } = "";
    public bool HasApiKey { get; set; }
    public string KeyLast4 { get; set; } = "";
    public bool SupportsFunctionCalling { get; set; }
    public bool UseToolRoleForFunctionResponses { get; set; }
    public string ReasoningEffort { get; set; } = LlmReasoningEfforts.Auto;
    public double? Temperature { get; set; }
    public double? TopP { get; set; }
    public int MaxContextTokens { get; set; }
    public int MaxResponseTokens { get; set; }
    public int ConfigVersion { get; set; }
    public bool IsEnabled { get; set; }
    /// <summary>
    /// True when the config was successfully validated and saved through the
    /// BYOK setup flow, so it is safe to use as the default chat runner.
    /// </summary>
    public bool IsUsable { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? LastValidatedUtc { get; set; }
    public string? LastValidationError { get; set; }
}

/// <summary>Save/test request. A blank ApiKey means "keep the existing key".</summary>
public class ByokConfigRequest
{
    public string Provider { get; set; } = "";
    public string Model { get; set; } = "";
    public string? ApiKey { get; set; }
    public bool SupportsFunctionCalling { get; set; } = true;
    public bool UseToolRoleForFunctionResponses { get; set; } = true;
    public string ReasoningEffort { get; set; } = LlmReasoningEfforts.Auto;
    public double? Temperature { get; set; }
    public double? TopP { get; set; }
    public int MaxContextTokens { get; set; } = 32000;
    public int MaxResponseTokens { get; set; } = 4000;

    public override string ToString()
    {
        return $"ByokConfigRequest(Provider={Provider}, Model={Model}, ReasoningEffort={ReasoningEffort}, Temperature={Temperature}, TopP={TopP}, SupportsFunctionCalling={SupportsFunctionCalling}, UseToolRoleForFunctionResponses={UseToolRoleForFunctionResponses}, MaxContextTokens={MaxContextTokens}, MaxResponseTokens={MaxResponseTokens}, ApiKey=<redacted>)";
    }
}
