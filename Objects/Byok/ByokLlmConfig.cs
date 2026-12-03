namespace NetworkMonitor.Objects.Byok;

/// <summary>
/// Per-session BYOK configuration sent from the backend to the LLM worker.
/// The API key is always encrypted; the worker decrypts it just before creating
/// the runner. This type is intentionally kept free of any provider secrets in
/// its string representation.
/// </summary>
public class ByokLlmConfig
{
    public string Provider { get; set; } = "";
    public string Model { get; set; } = "";
    public string ChatCompletionsUrl { get; set; } = "";
    public string EncryptedApiKey { get; set; } = "";
    public bool SupportsFunctionCalling { get; set; } = true;
    public bool UseToolRoleForFunctionResponses { get; set; } = true;
    public string ReasoningEffort { get; set; } = LlmReasoningEfforts.Auto;
    public double? Temperature { get; set; }
    public double? TopP { get; set; }
    public int MaxContextTokens { get; set; } = 32000;
    public int MaxResponseTokens { get; set; } = 4000;
    public int ConfigVersion { get; set; }

    public override string ToString()
    {
        return $"ByokLlmConfig(Provider={Provider}, Model={Model}, Url={ChatCompletionsUrl}, ReasoningEffort={ReasoningEffort}, Temperature={Temperature}, TopP={TopP}, MaxContextTokens={MaxContextTokens}, MaxResponseTokens={MaxResponseTokens}, ConfigVersion={ConfigVersion}, Key=<redacted>)";
    }
}
