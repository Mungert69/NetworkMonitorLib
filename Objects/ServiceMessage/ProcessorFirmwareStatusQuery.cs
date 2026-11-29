using System;
using System.Text.Json.Serialization;

namespace NetworkMonitor.Objects.ServiceMessage;

public sealed class ProcessorFirmwareStatusQuery : IBackendSignedMessage
{
    public const string Exchange = "dataFirmwareStatusQuery";

    public string QueryId { get; set; } = string.Empty;
    public string AppID { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public string? RequestId { get; set; }
    public string BackendSignature { get; set; } = string.Empty;
}

public sealed class ProcessorFirmwareStatusResult : IBackendSignedMessage
{
    public const string Exchange = "serviceFirmwareStatusResult";

    public string QueryId { get; set; } = string.Empty;
    public string? RequestId { get; set; }
    public string? Version { get; set; }
    public string? Status { get; set; }
    public DateTimeOffset? SentAtUtc { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? StatusAtUtc { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; set; }
    public string BackendSignature { get; set; } = string.Empty;
}
