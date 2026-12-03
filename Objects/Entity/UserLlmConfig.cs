using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NetworkMonitor.Objects.Entity;

/// <summary>
/// Encrypted per-user BYOK provider configuration. The API key is stored only
/// as ciphertext and is never exposed by the user API.
/// </summary>
[Table("UserLlmConfigs")]
public class UserLlmConfig
{
    [Key]
    public int Id { get; set; }

    [MaxLength(50)]
    public string UserId { get; set; } = "";

    [MaxLength(50)]
    public string Provider { get; set; } = "";

    [MaxLength(200)]
    public string Model { get; set; } = "";

    [MaxLength(500)]
    public string? BaseUrl { get; set; }

    [MaxLength(4000)]
    public string EncryptedApiKey { get; set; } = "";

    [MaxLength(8)]
    public string KeyLast4 { get; set; } = "";

    public bool SupportsFunctionCalling { get; set; } = true;

    public bool UseToolRoleForFunctionResponses { get; set; } = true;

    [MaxLength(20)]
    public string ReasoningEffort { get; set; } = LlmReasoningEfforts.Auto;

    /// <summary>Null means "use the provider/model default".</summary>
    public double? Temperature { get; set; }

    /// <summary>Null means "use the provider/model default".</summary>
    public double? TopP { get; set; }

    public int MaxContextTokens { get; set; } = 32000;

    public int MaxResponseTokens { get; set; } = 4000;

    public int ConfigVersion { get; set; } = 1;

    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedUtc { get; set; }

    public DateTime UpdatedUtc { get; set; }

    public DateTime? LastValidatedUtc { get; set; }

    [MaxLength(500)]
    public string? LastValidationError { get; set; }
}
