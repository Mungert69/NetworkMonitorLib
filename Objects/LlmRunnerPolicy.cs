using System;
using System.Collections.Generic;

namespace NetworkMonitor.Objects;

/// <summary>
/// Policy for runner capabilities that affect account token usage. Keeping
/// this in one place avoids concrete runner-name checks in function handlers.
/// </summary>
public static class LlmRunnerPolicy
{
    private static readonly HashSet<string> AccountTokenRunners =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "TurboLLM"
        };

    public static bool UsesAccountTokens(string? runnerType) =>
        !string.IsNullOrWhiteSpace(runnerType)
        && AccountTokenRunners.Contains(runnerType);
}
