using System.Text.Json.Serialization;

namespace NetworkMonitor.Security;

public enum SecurityLevel
{
    None = 0,
    Medium = 1,
    High = 2,
    Extreme = 3
}

public enum ApprovalScope
{
    Exact = 0,
    Type = 1,
    AllTypes = 2
}

public enum DefaultApprovalScope
{
    Exact = 0,
    Type = 1,
    AskEveryTime = 2
}

public enum ApprovalLifetime
{
    UntilRevoked = 0,
    Hours24 = 1,
    Days7 = 2,
    Days30 = 3
}

public enum SensitiveOperationKind
{
    NotSensitive = 0,
    Nmap = 1,
    Metasploit = 2,
    CodeCreation = 3,
    ProcessorOperation = 4
}

public enum SenderAuthenticationResult
{
    Authenticated = 0,
    Rejected = 1,
    NotAvailable = 2
}

public enum ApprovalPromptOutcome
{
    Denied = 0,
    AllowOnce = 1,
    Remember = 2,
    Unavailable = 3
}

public sealed class SecuritySettings
{
    public int SchemaVersion { get; set; } = 1;
    public SecurityLevel Level { get; set; } = SecurityLevel.None;
    public SecurityDefaults Defaults { get; set; } = new();
    public HighAuthSettings HighAuth { get; set; } = new();
    public bool AllowTypeWideCodeApproval { get; set; }
    public List<ApprovalRule> Approvals { get; set; } = new();

    [JsonIgnore]
    public bool IsValid { get; set; } = true;

    [JsonIgnore]
    public string? ValidationError { get; set; }
}

public sealed class SecurityDefaults
{
    public DefaultApprovalScope RuntimeCommandScope { get; set; } = DefaultApprovalScope.Exact;
    public DefaultApprovalScope CodeCreationScope { get; set; } = DefaultApprovalScope.Exact;
    public ApprovalLifetime Lifetime { get; set; } = ApprovalLifetime.UntilRevoked;
    public int PromptTimeoutSeconds { get; set; } = 120;
}

public sealed class HighAuthSettings
{
    public string BrokerUrl { get; set; } = string.Empty;
    public string BrokerJwksUrl { get; set; } = string.Empty;
    public string BrokerPublicKeyPem { get; set; } = string.Empty;
    public string EnrollmentKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 8;
    public int BrokerClockSkewSeconds { get; set; } = 120;
}

public sealed class ApprovalRule
{
    public string Id { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public ApprovalScope Scope { get; set; } = ApprovalScope.Exact;

    /// <summary>Raw payload accepted from hand-edited configuration. UI-created rules store hashes instead.</summary>
    public string? Arguments { get; set; }
    public string? ArgumentsSha256 { get; set; }
    public string? SourceSha256 { get; set; }
    public string? Summary { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public int UseCount { get; set; }
}

public sealed class SensitiveOperationRequest
{
    public string Operation { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public bool UseDefaultEndpoint { get; set; }
    public string? CallingService { get; set; }
    public string? AgentId { get; set; }
    public string? MessageId { get; set; }
    public string RequestSessionId { get; set; } = string.Empty;
    public string RequestingUserId { get; set; } = string.Empty;
}

public sealed class ApprovalPromptRequest
{
    public SensitiveOperationRequest Request { get; set; } = new();
    public SensitiveOperationKind Kind { get; set; }
    public string EffectiveType { get; set; } = string.Empty;
    public string Fingerprint { get; set; } = string.Empty;
    public DefaultApprovalScope DefaultScope { get; set; } = DefaultApprovalScope.Exact;
    public ApprovalLifetime DefaultLifetime { get; set; } = ApprovalLifetime.UntilRevoked;
    public bool CanRemember { get; set; } = true;
    public bool AllowTypeWideCodeApproval { get; set; }
    public int TimeoutSeconds { get; set; } = 120;
    public string Summary { get; set; } = string.Empty;
}

public sealed record ApprovalPromptResult(
    ApprovalPromptOutcome Outcome,
    ApprovalScope Scope = ApprovalScope.Exact,
    ApprovalLifetime Lifetime = ApprovalLifetime.UntilRevoked,
    string? Reason = null)
{
    public static ApprovalPromptResult Deny(string? reason = null) =>
        new(ApprovalPromptOutcome.Denied, Reason: reason);

    public static ApprovalPromptResult AllowOnce() =>
        new(ApprovalPromptOutcome.AllowOnce);

    public static ApprovalPromptResult Remember(ApprovalScope scope, ApprovalLifetime lifetime) =>
        new(ApprovalPromptOutcome.Remember, scope, lifetime);

    public static ApprovalPromptResult Unavailable(string? reason = null) =>
        new(ApprovalPromptOutcome.Unavailable, Reason: reason);
}

public sealed record ApprovalDecision(bool Allowed, string Reason, ApprovalRule? MatchedRule = null)
{
    public static ApprovalDecision Allow(string reason, ApprovalRule? rule = null) =>
        new(true, reason, rule);

    public static ApprovalDecision Deny(string reason) =>
        new(false, reason);
}
