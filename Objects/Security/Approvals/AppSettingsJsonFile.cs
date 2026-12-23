using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NetworkMonitor.Security;

/// <summary>Coordinates read/modify/write access to appsettings.json with atomic replacement.</summary>
public static class AppSettingsJsonFile
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> PathLocks =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true
    };

    public static string GetPath(string directoryOrPath)
    {
        if (string.IsNullOrWhiteSpace(directoryOrPath))
        {
            return Path.GetFullPath("appsettings.json");
        }

        return directoryOrPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFullPath(directoryOrPath)
            : Path.GetFullPath(Path.Combine(directoryOrPath, "appsettings.json"));
    }

    private static SemaphoreSlim GetPathLock(string path) =>
        PathLocks.GetOrAdd(Path.GetFullPath(path), _ => new SemaphoreSlim(1, 1));

    public static async Task<JsonObject> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(path);
        var gate = GetPathLock(fullPath);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadCoreAsync(fullPath, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public static async Task<JsonObject> UpdateAsync(
        string path,
        Func<JsonObject, JsonObject> mutate,
        CancellationToken cancellationToken = default)
    {
        if (mutate == null) throw new ArgumentNullException(nameof(mutate));

        var fullPath = Path.GetFullPath(path);
        var gate = GetPathLock(fullPath);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var root = await ReadCoreAsync(fullPath, cancellationToken).ConfigureAwait(false);
            var updated = mutate(root) ?? root;
            await AtomicWriteAsync(fullPath, updated.ToJsonString(WriteOptions), cancellationToken).ConfigureAwait(false);
            return updated;
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task<JsonObject> ReadCoreAsync(string fullPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(fullPath))
        {
            return new JsonObject();
        }

        var text = await File.ReadAllTextAsync(fullPath, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new JsonObject();
        }

        var node = JsonNode.Parse(text, documentOptions: new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        });

        return node as JsonObject ?? throw new InvalidDataException("appsettings.json root must be a JSON object.");
    }

    private static async Task AtomicWriteAsync(string fullPath, string text, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = Path.Combine(
            string.IsNullOrWhiteSpace(directory) ? "." : directory,
            $"{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await File.WriteAllTextAsync(tempPath, text, cancellationToken).ConfigureAwait(false);
            try
            {
                File.Move(tempPath, fullPath, overwrite: true);
            }
            catch (PlatformNotSupportedException)
            {
                File.Move(tempPath, fullPath, overwrite: true);
            }
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Best effort cleanup only.
            }
        }
    }
}
