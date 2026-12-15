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

    public ValueTask Execute(GameFile file, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(file.Path))
            throw new InvalidOperationException("file.Path was null");

        using var archive = File.OpenRead(file.Path);
        if (!string.IsNullOrEmpty(file.Hash))
        {
            if (!string.Equals(IOUtil.ComputeFileSHA1(archive), file.Hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Legacy Java archive SHA-1 mismatch.");

            archive.Position = 0;
        }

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

        return new ValueTask();
    }
}