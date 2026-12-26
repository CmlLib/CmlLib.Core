using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Tasks;

namespace CmlLib.Core.Test.FileExtractors;

public class LegacyJavaFileExtractorTests
{
    private const string Manifest = """
        {
          "windows": {
            "32": { "jre": { "url": "https://example.org/x86", "sha1": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" } },
            "64": { "jre": { "url": "https://example.org/x64", "sha1": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb" } }
          },
          "linux": { "64": { "jre": { "url": "https://example.org/linux" } } }
        }
        """;

    private readonly MinecraftPath path = new(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));

    [Theory]
    [InlineData("32", "x86", 'a')]
    [InlineData("64", "x64", 'b')]
    public async Task UsesTargetArchiveAndRejectsMismatchedBytes(string arch, string platform, char digit)
    {
        using var client = new HttpClient(new ManifestHandler());
        var extractor = new LegacyJavaFileExtractor(client, new MinecraftJavaPathResolver(path));
        var context = new RulesEvaluatorContext(new LauncherOSRule("windows", arch, ""));
        var token = TestContext.Current.CancellationToken;
        var file = Assert.Single(await extractor.Extract(path, null!, context, token));

        Assert.Equal($"https://example.org/{platform}", file.Url);
        Assert.Equal(new string(digit, 40), file.Hash);
        var task = Assert.Single(file.UpdateTask.OfType<LegacyJavaExtractionTask>());
        Assert.Equal(Path.Combine(path.Runtime, $"windows-{platform}", "m-legacy"), task.ExtractTo);

        var archive = Path.GetTempFileName();
        try
        {
            var download = file with { Path = archive };
            var error = await Assert.ThrowsAsync<InvalidDataException>(
                () => download.ExecuteUpdateTask(token).AsTask());
            Assert.Contains("SHA-1", error.Message);
        }
        finally
        {
            File.Delete(archive);
        }
    }

    [Fact]
    public async Task ExtractsVerifiedArchiveFromTheBeginning()
    {
        // LZMA-compressed ZIP containing marker.txt.
        var bytes = Convert.FromBase64String(
            "XQAAgAB+AAAAAAAAAAAoErxgKJfVckrYBdVKJt9yCzsaOLMgJSLrH+Xn7C0RGObc3WzxUiekEUNFPqVJ4HNYEJt6v+6l0ckCae598Gj5iZ2bLKBZ1UH/8dTwAA==");
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var file = new GameFile("jre.lzma")
            {
                Path = Path.Combine(directory.FullName, "jre.lzma"),
                Hash = "785851df00f545531f8b544a54a1ea1759744010"
            };
            File.WriteAllBytes(file.Path, bytes);

            var task = new LegacyJavaExtractionTask(directory.FullName);
            await task.Execute(file, TestContext.Current.CancellationToken);

            Assert.Equal("verified", File.ReadAllText(Path.Combine(directory.FullName, "marker.txt")));
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task RejectsMissingDigest()
    {
        using var client = new HttpClient(new ManifestHandler());
        var extractor = new LegacyJavaFileExtractor(client, new MinecraftJavaPathResolver(path));
        var context = new RulesEvaluatorContext(new LauncherOSRule("linux", "64", ""));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            extractor.Extract(path, null!, context, TestContext.Current.CancellationToken).AsTask());
    }

    private sealed class ManifestHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(Manifest) });
        }
    }
}
