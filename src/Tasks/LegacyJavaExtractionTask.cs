using CmlLib.Core.Internals;
using CmlLib.Core.Files;

namespace CmlLib.Core.Tasks;

public class LegacyJavaExtractionTask : IUpdateTask
{
    public LegacyJavaExtractionTask(string extractTo)
    {
        ExtractTo = extractTo;
    }

    public string ExtractTo { get; }

    internal string? TemporaryArchivePath { get; init; }

    public ValueTask Execute(GameFile file, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(file.Path))
            throw new InvalidOperationException("file.Path was null");

        try
        {
            using var archive = File.OpenRead(file.Path);
            var zipPath = Path.GetTempFileName();
            try
            {
                SevenZipWrapper.DecompressFileLZMA(archive, zipPath);
                SharpZipWrapper.Unzip(zipPath, ExtractTo, [], cancellationToken);
            }
            finally
            {
                File.Delete(zipPath);
            }
        }
        finally
        {
            if (file.Path == TemporaryArchivePath)
                File.Delete(file.Path);
        }

        return new ValueTask();
    }
}