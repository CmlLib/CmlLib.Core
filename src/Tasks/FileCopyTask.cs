using CmlLib.Core.Internals;
using CmlLib.Core.Files;

namespace CmlLib.Core.Tasks;

public class FileCopyTask : IUpdateTask
{
    public FileCopyTask(string dest) =>
        DestinationPath = dest;

    public string DestinationPath { get; }

    public ValueTask Execute(GameFile file, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(file.Path) || !File.Exists(file.Path))
            throw new InvalidOperationException("The source file does not exists");

        var orgFile = new FileInfo(file.Path);
        cancellationToken.ThrowIfCancellationRequested();

        var desFile = new FileInfo(DestinationPath);
        if (!DestinationMatches(orgFile, desFile, file.Hash))
        {
            IOUtil.CreateParentDirectory(DestinationPath);
            orgFile.CopyTo(desFile.FullName, true);
        }

        return new ValueTask();
    }

    private static bool DestinationMatches(FileInfo source, FileInfo destination, string? expectedHash)
    {
        if (!destination.Exists || source.Length != destination.Length)
            return false;

        if (string.IsNullOrEmpty(expectedHash))
            expectedHash = IOUtil.ComputeFileSHA1(source.FullName);

        var destinationHash = IOUtil.ComputeFileSHA1(destination.FullName);
        return string.Equals(destinationHash, expectedHash, StringComparison.OrdinalIgnoreCase);
    }
}
