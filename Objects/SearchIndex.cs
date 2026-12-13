using System;
using System.Collections.Generic;
using NetworkMonitor.Objects.ServiceMessage;

namespace NetworkMonitor.Objects;

public class CreateIndexRequest : IBackendSignedMessage
{
    public string IndexName { get; set; } = "";
    public string JsonMapping { get; set; } = "";
    public string JsonFile { get; set; } = "";
    public bool RecreateIndex { get; set; } = false;
    public bool IncrementalUpdate { get; set; } = false;
    public string AppID { get; set; } = "";
    public string AuthKey { get; set; } = "";

    public string MessageID { get; set; } = "";
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public bool CreateFromJsonDataDir { get; set; } = false;
    public string ResponseExchange { get; set; } = "";
    public string BackendSignature { get; set; } = "";
}
public enum VectorSearchMode
{
    content,     // default
    question,
    summary
}

public static class VectorSearchModeHelper
{
    public static VectorSearchMode Parse(string value)
    {
        if (Enum.TryParse<VectorSearchMode>(value, true, out var mode))
            return mode;
        return VectorSearchMode.content;
    }

    public static string ToString(VectorSearchMode mode)
    {
        return mode.ToString();
    }

    public static bool IsValid(string value)
    {
        return Enum.TryParse<VectorSearchMode>(value, true, out _);
    }

    public static IEnumerable<string> GetAllModes()
    {
        return Enum.GetNames(typeof(VectorSearchMode));
    }
}
public class QueryIndexRequest : IBackendSignedMessage
{
    public string IndexName { get; set; } = "";
    public VectorSearchMode VectorSearchMode { get; set; } = VectorSearchMode.content;
    public string QueryText { get; set; } = "";
    public string UserId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public int TopK { get; set; } = 0;
    public bool IncludeToolTurns { get; set; } = false;
    public bool IncludeMetadata { get; set; } = false;
    public string AnchorDocId { get; set; } = "";
    public string AnchorChunkId { get; set; } = "";
    public int NeighborWindow { get; set; } = 0;
    public string FilterDocId { get; set; } = "";
    public string FilterChunkId { get; set; } = "";
    public string FilterContentType { get; set; } = "";
    public string FilterRecordType { get; set; } = "";
    public string FilterSourceFile { get; set; } = "";
    public string FilterSectionPath { get; set; } = "";
    public int FilterPageStart { get; set; } = 0;
    public int FilterPageEnd { get; set; } = 0;
    public int FilterChunkIndexMin { get; set; } = 0;
    public int FilterChunkIndexMax { get; set; } = 0;
    public string AppID { get; set; } = "";
    public string AuthKey { get; set; } = "";
    public string MessageID { get; set; } = "";
    public string LLMRunnerType { get; set; } = "";
    public string ResponseExchange { get; set; } = "";
    public List<QueryResultObj> QueryResults { get; set; } = new();
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string RoutingKey { get; set; } = "";
    public string BackendSignature { get; set; } = "";

    // String property for easy setting
    public void SetVectorSearchModeFromString(string value)
    {
        VectorSearchMode = VectorSearchModeHelper.Parse(value);
    }
}

public class QueryResultObj
{
    public string Input { get; set; }
    public string Output { get; set; }
    public float Score { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}


public class CreateSnapshotRequest : IBackendSignedMessage
{
    public string SnapshotRepo { get; set; } = "local_backup";
    public string SnapshotName { get; set; } = "";
    public string Indices { get; set; } = "documents,mitre,securitybooks,blogs";
    public string BackendSignature { get; set; } = "";
}
