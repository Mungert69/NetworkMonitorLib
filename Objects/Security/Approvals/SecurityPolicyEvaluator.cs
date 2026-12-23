using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace NetworkMonitor.Security;

public static class SecurityJson
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

public static class SecuritySettingsValidator
{
    public static bool Normalize(SecuritySettings settings, ILogger? logger = null, bool logWarnings = true)
    {
        if (settings == null)
        {
            return false;
        }

        settings.Defaults ??= new SecurityDefaults();
        settings.HighAuth ??= new HighAuthSettings();
        settings.Approvals ??= new List<ApprovalRule>();
        if (settings.Defaults.PromptTimeoutSeconds <= 0)
        {
            settings.Defaults.PromptTimeoutSeconds = 120;
        }

        var validRules = new List<ApprovalRule>();
        foreach (var rule in settings.Approvals)
        {
            if (rule == null) continue;

            rule.Operation = SensitiveOperationClassifier.NormalizeOperation(rule.Operation);
            if (!SensitiveOperationClassifier.IsSupportedOperation(rule.Operation))
            {
                if (logWarnings) logger?.LogWarning("Ignoring security approval rule for unsupported operation {Operation}.", rule.Operation);
                continue;
            }

            rule.Type = SensitiveOperationClassifier.NormalizeType(rule.Operation, rule.Type);
            if (string.IsNullOrWhiteSpace(rule.Type))
            {
                if (logWarnings) logger?.LogWarning("Ignoring security approval rule for {Operation} because Type is missing.", rule.Operation);
                continue;
            }

            if (rule.Operation.Equals("processorCommand", StringComparison.OrdinalIgnoreCase) &&
                SensitiveOperationClassifier.Classify(rule.Operation, rule.Type) == SensitiveOperationKind.NotSensitive)
            {
                if (logWarnings) logger?.LogWarning("Ignoring security approval rule for non-sensitive processor type {Type}.", rule.Type);
                continue;
            }

            if (rule.Scope == ApprovalScope.Exact && string.IsNullOrWhiteSpace(GetRuleHash(rule)))
            {
                if (logWarnings) logger?.LogWarning("Ignoring exact security approval rule for {Operation}/{Type} because no arguments or hash was supplied.", rule.Operation, rule.Type);
                continue;
            }

            validRules.Add(rule);
        }

        settings.Approvals = validRules;
        return true;
    }

    public static string? GetRuleHash(ApprovalRule rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.ArgumentsSha256))
        {
            return ApprovalFingerprint.NormalizeHash(rule.ArgumentsSha256);
        }
        if (!string.IsNullOrWhiteSpace(rule.SourceSha256))
        {
            return ApprovalFingerprint.NormalizeHash(rule.SourceSha256);
        }
        if (rule.Arguments != null)
        {
            return ApprovalFingerprint.Compute(rule.Arguments);
        }
        return null;
    }

    public static SecuritySettings CreateInvalid(string error) => new()
    {
        Level = SecurityLevel.None,
        IsValid = false,
        ValidationError = error
    };
}

public static class SecurityPolicyEvaluator
{
    public static ApprovalRule? FindMatchingApproval(
        SecuritySettings settings,
        SensitiveOperationRequest request,
        DateTimeOffset now)
    {
        if (settings == null || settings.Approvals == null || settings.Approvals.Count == 0)
        {
            return null;
        }

        var operation = SensitiveOperationClassifier.NormalizeOperation(request.Operation);
        var type = SensitiveOperationClassifier.NormalizeType(request.Operation, request.Type);
        var fingerprint = ApprovalFingerprint.ForRequest(request);

        foreach (var rule in settings.Approvals)
        {
            if (rule == null) continue;
            if (string.IsNullOrWhiteSpace(rule.Operation)) continue;
            if (!rule.Operation.Equals(operation, StringComparison.OrdinalIgnoreCase)) continue;

            if (rule.ExpiresAt.HasValue && rule.ExpiresAt.Value <= now) continue;

            if (rule.Scope == ApprovalScope.AllTypes)
            {
                return rule;
            }

            var ruleType = SensitiveOperationClassifier.NormalizeType(rule.Operation, rule.Type);
            if (!ruleType.Equals(type, StringComparison.OrdinalIgnoreCase)) continue;

            if (rule.Scope == ApprovalScope.Type)
            {
                return rule;
            }

            if (rule.Scope == ApprovalScope.Exact)
            {
                var ruleHash = SecuritySettingsValidator.GetRuleHash(rule);
                if (string.IsNullOrWhiteSpace(ruleHash)) continue;
                if (ruleHash.Equals(fingerprint, StringComparison.OrdinalIgnoreCase))
                {
                    return rule;
                }
            }
        }

        return null;
    }
}
