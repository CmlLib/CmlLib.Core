using CmlLib.Core.FileExtractors;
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
