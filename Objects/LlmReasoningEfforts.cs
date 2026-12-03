using System;
using System.Collections.Generic;

namespace NetworkMonitor.Objects;

/// <summary>
/// Logical reasoning levels understood by every runner. Provider adapters map
/// these values to the wire values each provider/model actually accepts.
/// </summary>
public static class LlmReasoningEfforts
{
    public const string Auto = "auto";
    public const string None = "none";
    public const string Low = "low";
    public const string Medium = "medium";
    public const string High = "high";
    public const string XHigh = "xhigh";
    public const string Max = "max";

    public static IReadOnlyList<string> All { get; } = new[]
    {
        Auto,
        None,
        Low,
        Medium,
        High,
        XHigh,
        Max
    };

    /// <summary>
    /// Returns the canonical lower-case value, or <see cref="Auto"/> when the
    /// value is empty or unknown.
    /// </summary>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Auto;
        }

        var trimmed = value.Trim().ToLowerInvariant();
        foreach (var allowed in All)
        {
            if (string.Equals(allowed, trimmed, StringComparison.Ordinal))
            {
                return allowed;
            }
        }

        return Auto;
    }

    /// <summary>
    /// True when the value is a concrete reasoning level (not auto/empty).
    /// </summary>
    public static bool IsExplicit(string? value)
    {
        var normalized = Normalize(value);
        return !string.Equals(normalized, Auto, StringComparison.Ordinal);
    }
}
