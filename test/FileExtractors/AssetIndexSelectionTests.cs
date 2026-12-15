using System.Security.Cryptography;
using System.Text;
using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class AssetIndexSelectionTests : IDisposable
{
    private const string Index = """{"objects":{"sample":{"hash":"abcd","size":4}}}""";
    private const string Url = "https://example.invalid/index.json";
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    private readonly MinecraftPath path;
    private readonly string indexPath;

    public AssetIndexSelectionTests()
    {
        path = new MinecraftPath(directory.FullName);
        indexPath = path.GetIndexFilePath("sample");
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
    }

    public void Dispose() => directory.Delete(true);

    [Fact]
    public async Task IdOnlyProfileUsesLocalIndex()
    {
        File.WriteAllText(indexPath, Index);
        Assert.Equal("sample", Assert.Single(await Extract()).Name);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{"objects":[]}""")]
    public async Task IdOnlyProfileSkipsMalformedIndex(string contents)
    {
        File.WriteAllText(indexPath, contents);
        Assert.Empty(await Extract());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{}")]
    public async Task MismatchDoesNotPublishDownload(string? previous)
    {
        if (previous != null)
            File.WriteAllText(indexPath, previous);

        await Assert.ThrowsAsync<InvalidDataException>(() => Extract(Url, new string('0', 40)));

        if (previous == null)
            Assert.False(File.Exists(indexPath));
        else
            Assert.Equal(previous, File.ReadAllText(indexPath));
    }

    [Fact]
    public async Task MatchingDownloadReplacesStaleIndex()
    {
        File.WriteAllText(indexPath, "{}");
        var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(Index)));

        Assert.Equal("sample", Assert.Single(await Extract(Url, hash)).Name);
        Assert.Equal(Index, File.ReadAllText(indexPath));
    }

    private async Task<GameFile[]> Extract(string? url = null, string? hash = null)
    {
        using var client = new HttpClient(new IndexHandler());
        var version = new MinecraftVersion("test")
        {
            AssetIndex = new AssetMetadata { Id = "sample", Url = url, Sha1 = hash }
        };
        var rules = new RulesEvaluatorContext(new LauncherOSRule(LauncherOSRule.Linux, LauncherOSRule.X64, ""));
        var files = await new AssetFileExtractor(client).Extract(path, version, rules, CancellationToken.None);
        return files.ToArray();
    }

    private sealed class IndexHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage { Content = new StringContent(Index) });
    }
}
