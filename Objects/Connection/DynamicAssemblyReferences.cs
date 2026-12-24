using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace NetworkMonitor.Connection;

internal static class DynamicAssemblyReferences
{
    public static List<MetadataReference> Load(NetConnectConfig netConfig, ILogger logger)
    {
        var uniqueReferences = new Dictionary<string, MetadataReference>(StringComparer.OrdinalIgnoreCase);
        string additionalDllsPath = Path.Combine(netConfig.CommandPath ?? string.Empty, "dlls");

        if (!Directory.Exists(additionalDllsPath))
        {
            logger.LogWarning("Failed to load additional DLLs : {Path} dir not found", additionalDllsPath);
            return new List<MetadataReference>();
        }

        logger.LogInformation("Loading additional DLLs from: {Path}", additionalDllsPath);
        foreach (var file in Directory.GetFiles(additionalDllsPath, "*.dll"))
        {
            var fileName = Path.GetFileName(file);
            if (uniqueReferences.ContainsKey(fileName))
            {
                logger.LogDebug("Skipped duplicate reference: {Path} (FileName: {FileName})", file, fileName);
                continue;
            }

            try
            {
                uniqueReferences[fileName] = MetadataReference.CreateFromFile(file);
                logger.LogInformation("Added reference: {Path} (FileName: {FileName})", file, fileName);
            }
            catch (Exception ex)
            {
                logger.LogWarning("Failed to load reference from {Path}: {Message}", file, ex.Message);
            }
        }

        logger.LogInformation("Total unique metadata references loaded: {Count}", uniqueReferences.Count);
        return uniqueReferences.Values.ToList();
    }
}
