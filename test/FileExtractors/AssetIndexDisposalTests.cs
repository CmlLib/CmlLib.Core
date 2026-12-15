using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;

namespace CmlLib.Core.Test.FileExtractors;

public class AssetIndexDisposalTests
{
    [Fact]
    public void FirstDisposesOwnedAssetIndex()
    {
        var index = new DisposableAssetIndex
        {
            AssetObjects = [new AssetObject("sample", "abcd", 4)]
        };
        var files = AssetFileExtractor.Extractor.ExtractTasksFromAssetIndex(
            index, new MinecraftPath(), "https://example.invalid/", dispose: true);

        Assert.Equal("sample", files.First().Name);
        Assert.True(index.IsDisposed);
    }

    private sealed class DisposableAssetIndex : MockAssetIndex, IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose() => IsDisposed = true;
    }
}
