using CmlLib.Core.FileExtractors;
using CmlLib.Core.Rules;
using CmlLib.Core.Files;
using CmlLib.Core.Version;

namespace CmlLib.Core.Benchmarks;

public class RandomFileExtractor : IFileExtractor
{
    private readonly string _parentPath;
    private string? _runPath;
    private readonly int _fileCount;
    private readonly int _fileSize;

    public RandomFileExtractor(string path, int fileCount, int fileSize)
    {
        _parentPath = Path.GetFullPath(path);
        _fileCount = fileCount;
        _fileSize = fileSize;
    }

    public void Setup()
    {
        _runPath ??= Directory.CreateDirectory(
            Path.Combine(_parentPath, Guid.NewGuid().ToString("N"))).FullName;

        for (int i = 0; i < _fileCount; i++)
        {
            var dummyFilePath = Path.Combine(_runPath, i + ".dat");
            using var fs = File.Create(dummyFilePath);

            var bufferSize = 1024 * 8;
            var buffer = new byte[bufferSize];
            var size = 0;
            while (size < _fileSize)
            {
                Random.Shared.NextBytes(buffer);
                fs.Write(buffer, 0, bufferSize);
                size += bufferSize;
            }

        }
    }

    public void Cleanup()
    {
        if (_runPath == null)
            return;

        Directory.Delete(_runPath, recursive: true);
        _runPath = null;
    }

    public ValueTask<IEnumerable<GameFile>> Extract(MinecraftPath path, IVersion version, RulesEvaluatorContext rulesContext, CancellationToken cancellationToken)
    {
        var result = extract();
        return new ValueTask<IEnumerable<GameFile>>(result);
    }

    private IEnumerable<GameFile> extract()
    {
        if (_runPath == null)
            throw new InvalidOperationException("Call Setup before extracting files.");

        foreach (var filePath in Directory.GetFiles(_runPath))
        {
            var file = new GameFile(filePath)
            {
                Path = filePath,
                Hash = "-"
            };

            yield return file;
        }
    }
}