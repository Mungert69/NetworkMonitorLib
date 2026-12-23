using Microsoft.Extensions.Logging;

namespace NetworkMonitor.Security;

public interface ISenderAuthenticationVerifier
{
    Task<SenderAuthenticationResult> AuthenticateAsync(
        SensitiveOperationRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class NotConfiguredSenderAuthenticationVerifier : ISenderAuthenticationVerifier
{
    public Task<SenderAuthenticationResult> AuthenticateAsync(
        SensitiveOperationRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(SenderAuthenticationResult.NotAvailable);
}

public interface IApprovalPrompt
{
    Task<ApprovalPromptResult> RequestApprovalAsync(
        ApprovalPromptRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class UnavailableApprovalPrompt : IApprovalPrompt
{
    public Task<ApprovalPromptResult> RequestApprovalAsync(
        ApprovalPromptRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ApprovalPromptResult.Unavailable("No interactive approver is available."));
}

public interface ISensitiveOperationGate
{
    Task<ApprovalDecision> AuthorizeAsync(
        SensitiveOperationRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>Used only as a backwards-compatible fallback when a host does not register a real gate.</summary>
public sealed class DisabledSensitiveOperationGate : ISensitiveOperationGate
{
    public Task<ApprovalDecision> AuthorizeAsync(
        SensitiveOperationRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ApprovalDecision.Allow("Security gate is disabled."));
}

public sealed class SensitiveOperationGate : ISensitiveOperationGate
{
    private readonly ISecuritySettingsStore _store;
    private readonly ISenderAuthenticationVerifier _authenticationVerifier;
    private readonly IApprovalPrompt _prompt;
    private readonly ILogger _logger;
    private readonly TimeProvider _timeProvider;

    public SensitiveOperationGate(
        ISecuritySettingsStore store,
        ISenderAuthenticationVerifier authenticationVerifier,
        IApprovalPrompt prompt,
        ILogger logger,
        TimeProvider? timeProvider = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _authenticationVerifier = authenticationVerifier ?? throw new ArgumentNullException(nameof(authenticationVerifier));
        _prompt = prompt ?? throw new ArgumentNullException(nameof(prompt));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<ApprovalDecision> AuthorizeAsync(
        SensitiveOperationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        var kind = SensitiveOperationClassifier.Classify(request);
        if (kind == SensitiveOperationKind.NotSensitive)
        {
            return ApprovalDecision.Allow("Operation is not sensitive.");
        }

        SecuritySettings settings;
        try
        {
            settings = await _store.GetAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read security settings; denying sensitive operation.");
            return ApprovalDecision.Deny("Security settings could not be loaded");
        }

        if (!settings.IsValid)
        {
            _logger.LogWarning("Security configuration is invalid; denying sensitive operation {Operation}/{Type}: {Error}",
                request.Operation, request.Type, settings.ValidationError);
            return ApprovalDecision.Deny("Security configuration is invalid");
        }

        if (settings.Level == SecurityLevel.None)
        {
            return ApprovalDecision.Allow("Security level is None.");
        }

        var isExtreme = settings.Level == SecurityLevel.Extreme;

        if (settings.Level == SecurityLevel.High || isExtreme)
        {
            SenderAuthenticationResult authResult;
            try
            {
                authResult = await _authenticationVerifier.AuthenticateAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Sender authentication failed with an exception.");
                authResult = SenderAuthenticationResult.Rejected;
            }

            if (authResult != SenderAuthenticationResult.Authenticated)
            {
                _logger.LogWarning("Denied sensitive operation {Operation}/{Type} because sender authentication returned {Result}.",
                    request.Operation, request.Type, authResult);
                return ApprovalDecision.Deny("Sender authentication required");
            }
        }

        var now = _timeProvider.GetUtcNow();
        if (!isExtreme)
        {
            var matchedRule = SecurityPolicyEvaluator.FindMatchingApproval(settings, request, now);
            if (matchedRule != null)
            {
                _logger.LogInformation("Allowed sensitive operation {Operation}/{Type} using remembered approval {RuleId} (scope {Scope}).",
                    request.Operation, request.Type, matchedRule.Id, matchedRule.Scope);
                await TouchApprovalAsync(matchedRule, now, cancellationToken).ConfigureAwait(false);
                return ApprovalDecision.Allow("Remembered approval matched.", matchedRule);
            }
        }
        else
        {
            _logger.LogInformation("Extreme security requires an approval prompt for {Operation}/{Type}; remembered approvals are ignored.",
                request.Operation, request.Type);
        }

        var effectiveType = SensitiveOperationClassifier.NormalizeType(request.Operation, request.Type);
        var fingerprint = ApprovalFingerprint.ForRequest(request);
        var defaultScope = kind == SensitiveOperationKind.CodeCreation
            ? settings.Defaults.CodeCreationScope
            : settings.Defaults.RuntimeCommandScope;
        var canRemember = !isExtreme && defaultScope != DefaultApprovalScope.AskEveryTime;
        if (kind == SensitiveOperationKind.CodeCreation &&
            !settings.AllowTypeWideCodeApproval &&
            defaultScope == DefaultApprovalScope.Type)
        {
            defaultScope = DefaultApprovalScope.Exact;
        }

        var promptRequest = new ApprovalPromptRequest
        {
            Request = request,
            Kind = kind,
            EffectiveType = effectiveType,
            Fingerprint = fingerprint,
            DefaultScope = defaultScope,
            DefaultLifetime = settings.Defaults.Lifetime,
            CanRemember = canRemember,
            AllowTypeWideCodeApproval = settings.AllowTypeWideCodeApproval,
            TimeoutSeconds = settings.Defaults.PromptTimeoutSeconds > 0 ? settings.Defaults.PromptTimeoutSeconds : 120,
            Summary = SensitiveOperationDisplay.Summarize(request)
        };

        ApprovalPromptResult promptResult;
        try
        {
            promptResult = await _prompt.RequestApprovalAsync(promptRequest, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Approval request for {Operation}/{Type} was cancelled.", request.Operation, request.Type);
            return ApprovalDecision.Deny("Approval request was cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Approval prompt failed for {Operation}/{Type}.", request.Operation, request.Type);
            return ApprovalDecision.Deny("Approval prompt failed");
        }

        switch (promptResult.Outcome)
        {
            case ApprovalPromptOutcome.AllowOnce:
                _logger.LogInformation("Allowed sensitive operation {Operation}/{Type} once.", request.Operation, request.Type);
                return ApprovalDecision.Allow("Approved once by user.");

            case ApprovalPromptOutcome.Remember when isExtreme:
                _logger.LogInformation("Allowed sensitive operation {Operation}/{Type} once (Extreme mode does not remember approvals).",
                    request.Operation, request.Type);
                return ApprovalDecision.Allow("Approved once by user.");

            case ApprovalPromptOutcome.Remember:
            {
                var scope = promptResult.Scope;
                if (kind == SensitiveOperationKind.CodeCreation &&
                    (scope == ApprovalScope.Type || scope == ApprovalScope.AllTypes) &&
                    !settings.AllowTypeWideCodeApproval)
                {
                    scope = ApprovalScope.Exact;
                }

                var rule = CreateApprovalRule(request, kind, effectiveType, fingerprint, scope, promptResult.Lifetime, now);
                if (_store.CanWrite)
                {
                    try
                    {
                        await _store.UpdateAsync(current => AddOrUpdateRule(current, rule), cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unable to persist remembered approval for {Operation}/{Type}.", request.Operation, request.Type);
                    }
                }

                _logger.LogInformation("Allowed sensitive operation {Operation}/{Type} and remembered approval {RuleId} (scope {Scope}).",
                    request.Operation, request.Type, rule.Id, scope);
                return ApprovalDecision.Allow("Approved and remembered by user.", rule);
            }

            case ApprovalPromptOutcome.Unavailable:
                _logger.LogWarning("Denied sensitive operation {Operation}/{Type}: {Reason}",
                    request.Operation, request.Type, promptResult.Reason ?? "approval prompt unavailable");
                return ApprovalDecision.Deny("No interactive approver is available. Configure an approval rule or enable the UI.");

            default:
                _logger.LogInformation("Denied sensitive operation {Operation}/{Type} by user.", request.Operation, request.Type);
                return ApprovalDecision.Deny(promptResult.Reason ?? "Denied by user");
        }
    }

    private async Task TouchApprovalAsync(ApprovalRule rule, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!_store.CanWrite || string.IsNullOrWhiteSpace(rule.Id)) return;

        try
        {
            await _store.UpdateAsync(current =>
            {
                var stored = current.Approvals.FirstOrDefault(r =>
                    !string.IsNullOrWhiteSpace(r.Id) &&
                    r.Id.Equals(rule.Id, StringComparison.OrdinalIgnoreCase));
                if (stored != null)
                {
                    stored.LastUsedAt = now;
                    stored.UseCount = stored.UseCount < int.MaxValue ? stored.UseCount + 1 : stored.UseCount;
                }
                return current;
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Unable to update last-used metadata for approval {RuleId}.", rule.Id);
        }
    }

    private static ApprovalRule CreateApprovalRule(
        SensitiveOperationRequest request,
        SensitiveOperationKind kind,
        string effectiveType,
        string fingerprint,
        ApprovalScope scope,
        ApprovalLifetime lifetime,
        DateTimeOffset now)
    {
        var rule = new ApprovalRule
        {
            Id = Guid.NewGuid().ToString("N"),
            Operation = SensitiveOperationClassifier.NormalizeOperation(request.Operation),
            Type = scope == ApprovalScope.AllTypes ? "*" : effectiveType,
            Scope = scope,
            Summary = scope == ApprovalScope.AllTypes
                ? $"{SensitiveOperationClassifier.NormalizeOperation(request.Operation)} · all types"
                : SensitiveOperationDisplay.Summarize(request),
            CreatedAt = now,
            LastUsedAt = now,
            UseCount = 1,
            ExpiresAt = ComputeExpiry(now, lifetime)
        };

        if (scope == ApprovalScope.Exact)
        {
            if (kind == SensitiveOperationKind.CodeCreation)
            {
                rule.SourceSha256 = fingerprint;
            }
            else
            {
                rule.ArgumentsSha256 = fingerprint;
            }
        }

        return rule;
    }

    private static DateTimeOffset? ComputeExpiry(DateTimeOffset now, ApprovalLifetime lifetime) => lifetime switch
    {
        ApprovalLifetime.Hours24 => now.AddHours(24),
        ApprovalLifetime.Days7 => now.AddDays(7),
        ApprovalLifetime.Days30 => now.AddDays(30),
        _ => null
    };

    private static SecuritySettings AddOrUpdateRule(SecuritySettings settings, ApprovalRule newRule)
    {
        settings.Approvals ??= new List<ApprovalRule>();
        var newHash = SecuritySettingsValidator.GetRuleHash(newRule);

        var existing = settings.Approvals.FirstOrDefault(rule =>
            rule.Operation.Equals(newRule.Operation, StringComparison.OrdinalIgnoreCase) &&
            SensitiveOperationClassifier.NormalizeType(rule.Operation, rule.Type)
                .Equals(newRule.Type, StringComparison.OrdinalIgnoreCase) &&
            rule.Scope == newRule.Scope &&
            string.Equals(SecuritySettingsValidator.GetRuleHash(rule), newHash, StringComparison.OrdinalIgnoreCase));

        if (existing != null)
        {
            existing.Summary = newRule.Summary;
            existing.ExpiresAt = newRule.ExpiresAt;
            existing.LastUsedAt = newRule.LastUsedAt;
            existing.CreatedAt = newRule.CreatedAt;
            existing.UseCount = Math.Max(1, existing.UseCount + 1);
            return settings;
        }

        settings.Approvals.Add(newRule);
        return settings;
    }
}
