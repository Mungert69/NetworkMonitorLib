using System;
using System.IO;

namespace NetworkMonitorLib.Tests.Objects.Connection;

internal sealed class TestReferenceDirectory : IDisposable
{
    private readonly bool _ownsDirectory;

    public string CommandPath { get; }

    public TestReferenceDirectory(string? directory = null)
    {
        if (directory == null)
        {
            CommandPath = Directory.CreateTempSubdirectory("nm-dynamic-references-").FullName;
            _ownsDirectory = true;
        }
        else
        {
            Directory.CreateDirectory(directory);
            CommandPath = directory;
        }

        var dllsPath = Directory.CreateDirectory(Path.Combine(CommandPath, "dlls")).FullName;
        var sources = new[]
        {
            AppContext.BaseDirectory,
            Path.GetDirectoryName(typeof(object).Assembly.Location)
        };

        foreach (var source in sources)
        {
            if (string.IsNullOrWhiteSpace(source) || !Directory.Exists(source)) continue;
            foreach (var file in Directory.GetFiles(source, "*.dll"))
            {
                var target = Path.Combine(dllsPath, Path.GetFileName(file));
                if (File.Exists(target)) continue;
                try
                {
                    File.CreateSymbolicLink(target, file);
                }
                catch
                {
                    File.Copy(file, target);
                }
            }
        }
    }

    public void Dispose()
    {
        if (_ownsDirectory && Directory.Exists(CommandPath))
        {
            Directory.Delete(CommandPath, true);
        }
    }
}
