using System.Collections.Generic;

namespace NetworkMonitor.Objects;

/// <summary>
/// Signed-envelope-free RabbitMQ request for generic image generation. Data
/// only sends prompt metadata; provider URL, key and model stay in
/// NetworkMonitorLLM.
/// </summary>
public sealed class ImageGenerationRequest
{
    public string MessageID { get; set; } = "";
    public string AppID { get; set; } = "data";
    public string Prompt { get; set; } = "";
    public string ResponseExchange { get; set; } = "oa.imagegen.reply";
    public string RoutingKey { get; set; } = "";
}

public sealed class GeneratedImageData
{
    public string Base64 { get; set; } = "";
    public string RevisedPrompt { get; set; } = "";
}

public sealed class ImageGenerationResult
{
    public string MessageID { get; set; } = "";
    public string AppID { get; set; } = "";
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public List<GeneratedImageData> Images { get; set; } = new();
}
