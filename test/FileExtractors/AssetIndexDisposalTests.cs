using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;

namespace CmlLib.Core.Test.FileExtractors;

public class AssetIndexDisposalTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void StoppingAfterFirstRespectsIndexOwnership(bool dispose, int expectedDisposals)
    {
        var index = new DisposableAssetIndex();
        var files = Extract(index, dispose);

        Assert.Equal("sample", files.First().Name);
        Assert.Equal(expectedDisposals, index.Disposals);
    }

    [Fact]
    public void CompletingEnumerationDisposesOwnedIndexOnce()
    {
        var index = new DisposableAssetIndex();

        Assert.Single(Extract(index, dispose: true));
        Assert.Equal(1, index.Disposals);
    }

    [Fact]
    public void ExtractionFailureDisposesOwnedIndex()
    {
        var index = new DisposableAssetIndex
        {
            AssetObjects = [new AssetObject("invalid", "a", 1)]
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => Extract(index, dispose: true).First());
        Assert.Equal(1, index.Disposals);
    }

    private static IEnumerable<GameFile> Extract(DisposableAssetIndex index, bool dispose) =>
        AssetFileExtractor.Extractor.ExtractTasksFromAssetIndex(
            index, new MinecraftPath(), "https://example.invalid/", dispose);

    private sealed class DisposableAssetIndex : MockAssetIndex, IDisposable
    {
        public DisposableAssetIndex()
        {
            AssetObjects = [new AssetObject("sample", "abcd", 4)];
        }

        public int Disposals { get; private set; }

        public void Dispose() => Disposals++;
    }
}
