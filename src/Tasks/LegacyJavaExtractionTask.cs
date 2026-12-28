using CmlLib.Core.Internals;
using CmlLib.Core.Files;

namespace CmlLib.Core.Tasks;

public class LegacyJavaExtractionTask : IUpdateTask
{
    private readonly string? _temporaryArchivePath;

    public LegacyJavaExtractionTask(string extractTo) : this(extractTo, null)
    {
    }

    public LegacyJavaExtractionTask(string extractTo, string? temporaryArchivePath)
    {
        ExtractTo = extractTo;
        _temporaryArchivePath = temporaryArchivePath;
    }

    public string ExtractTo { get; }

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
            if (file.Path == _temporaryArchivePath)
                File.Delete(file.Path);
        }

        return new ValueTask();
    }
}