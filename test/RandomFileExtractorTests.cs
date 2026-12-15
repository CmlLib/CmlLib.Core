using CmlLib.Core.Benchmarks;

namespace CmlLib.Core.Test;

public class RandomFileExtractorTests
{
    [Fact]
    public async Task CleanupPreservesParentFilesAndOtherRuns()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var marker = Path.Combine(root.FullName, "marker.txt");
            var numbered = Path.Combine(root.FullName, "0.dat");
            File.WriteAllText(marker, "marker");
            File.WriteAllText(numbered, "original");

            var first = new RandomFileExtractor(root.FullName, 1, 8);
            var second = new RandomFileExtractor(root.FullName, 1, 8);
            first.Setup();
            second.Setup();

            var files = await first.Extract(null!, null!, null!, TestContext.Current.CancellationToken);
            var generated = Assert.Single(files).Path!;
            Assert.Equal("0.dat", Path.GetFileName(generated));
            Assert.True(File.Exists(generated));
            Assert.Equal(2, root.GetDirectories().Length);

            first.Cleanup();
            Assert.False(Directory.Exists(Path.GetDirectoryName(generated)));
            var remaining = Assert.Single(root.GetDirectories());
            Assert.True(File.Exists(Path.Combine(remaining.FullName, "0.dat")));

            second.Cleanup();
            Assert.Empty(root.GetDirectories());
            Assert.Equal("marker", File.ReadAllText(marker));
            Assert.Equal("original", File.ReadAllText(numbered));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
