using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace NetworkMonitor.Security;

public static class SensitiveOperationClassifier
{
    public static bool IsSupportedOperation(string? operation)
    {
        if (string.IsNullOrWhiteSpace(operation)) return false;
        return operation.Equals("processorScan", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("processorCommand", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("addCmdProcessor", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("addConnect", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("deleteCmdProcessor", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("deleteConnect", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("getCmdProcessorSource", StringComparison.OrdinalIgnoreCase)
            || operation.Equals("getConnectSource", StringComparison.OrdinalIgnoreCase);
    }

    public static SensitiveOperationKind Classify(string? operation, string? type)
    {
        if (string.IsNullOrWhiteSpace(operation)) return SensitiveOperationKind.NotSensitive;

        if (operation.Equals("processorScan", StringComparison.OrdinalIgnoreCase))
        {
            return SensitiveOperationKind.Nmap;
        }

        if (operation.Equals("addCmdProcessor", StringComparison.OrdinalIgnoreCase) ||
            operation.Equals("addConnect", StringComparison.OrdinalIgnoreCase))
        {
            return SensitiveOperationKind.CodeCreation;
        }

        if (operation.Equals("deleteCmdProcessor", StringComparison.OrdinalIgnoreCase) ||
            operation.Equals("deleteConnect", StringComparison.OrdinalIgnoreCase) ||
            operation.Equals("getCmdProcessorSource", StringComparison.OrdinalIgnoreCase) ||
            operation.Equals("getConnectSource", StringComparison.OrdinalIgnoreCase))
        {
            return SensitiveOperationKind.ProcessorOperation;
        }

        if (operation.Equals("processorCommand", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedType = (type ?? string.Empty).Trim();
            if (normalizedType.Equals("Nmap", StringComparison.OrdinalIgnoreCase))
            {
                return SensitiveOperationKind.Nmap;
            }
            if (normalizedType.Equals("Meta", StringComparison.OrdinalIgnoreCase) ||
                normalizedType.Equals("MetaLive", StringComparison.OrdinalIgnoreCase))
            {
                return SensitiveOperationKind.Metasploit;
            }
            return SensitiveOperationKind.ProcessorOperation;
        }

        return SensitiveOperationKind.NotSensitive;
    }

    public static SensitiveOperationKind Classify(SensitiveOperationRequest request) =>
        Classify(request.Operation, request.Type);

    public static string NormalizeOperation(string? operation) => (operation ?? string.Empty).Trim();

    public static string NormalizeType(string? operation, string? type)
    {
        if ((operation ?? string.Empty).Trim().Equals("processorScan", StringComparison.OrdinalIgnoreCase))
        {
            return "Nmap";
        }
        return (type ?? string.Empty).Trim();
    }
}

public static class ApprovalFingerprint
{
    public static string Compute(string? payload)
    {
        var bytes = Encoding.UTF8.GetBytes(payload ?? string.Empty);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static string NormalizeHash(string? hash) => (hash ?? string.Empty).Trim().ToLowerInvariant();

    public static string GetPayload(SensitiveOperationRequest request)
    {
        var operation = SensitiveOperationClassifier.NormalizeOperation(request.Operation);
        if (operation.Equals("processorScan", StringComparison.OrdinalIgnoreCase))
        {
            return request.UseDefaultEndpoint ? "UseDefaultEndpoint=true" : "UseDefaultEndpoint=false";
        }
        return request.Arguments ?? string.Empty;
    }

    public static string ForRequest(SensitiveOperationRequest request) => Compute(GetPayload(request));
}

public static class SensitiveOperationDisplay
{
    public static string GetKindLabel(SensitiveOperationKind kind) => kind switch
    {
        SensitiveOperationKind.Nmap => "Nmap scan / command",
        SensitiveOperationKind.Metasploit => "Metasploit command",
        SensitiveOperationKind.CodeCreation => "C# code creation",
        SensitiveOperationKind.ProcessorOperation => "Processor command / operation",
        _ => "Operation"
    };

    public static string Summarize(SensitiveOperationRequest request)
    {
        var kind = SensitiveOperationClassifier.Classify(request);
        var operation = SensitiveOperationClassifier.NormalizeOperation(request.Operation);
        var type = SensitiveOperationClassifier.NormalizeType(request.Operation, request.Type);

        if (kind == SensitiveOperationKind.CodeCreation)
        {
            var source = request.Arguments ?? string.Empty;
            return $"{operation} · {type} · C# source ({source.Length:N0} chars)";
        }

        if (operation.Equals("processorScan", StringComparison.OrdinalIgnoreCase))
        {
            return $"processorScan · {type}" + (request.UseDefaultEndpoint ? " · default endpoint" : string.Empty);
        }

        var args = request.Arguments ?? string.Empty;
        var preview = args.Length > 160 ? args[..160] + "…" : args;
        return string.IsNullOrEmpty(preview)
            ? $"{operation} · {type}"
            : $"{operation} · {type} · {preview}";
    }

    public static string GetPreview(SensitiveOperationRequest request, int maxLength = 2000)
    {
        var args = request.Arguments ?? string.Empty;
        if (args.Length <= maxLength) return args;
        return args[..maxLength] + $"\n… ({args.Length - maxLength:N0} more characters)";
    }
}
