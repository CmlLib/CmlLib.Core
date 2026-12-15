using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class FileSequenceTests
{
    [Fact]
    public async Task JavaFilesCanBeEnumeratedAfterFirst()
    {
        const string json = """{"files":{"bin":{"type":"directory"},"bin/java":{"type":"file"}}}""";
        using var client = new HttpClient(new JsonHandler(json));
        var resolver = new MinecraftJavaManifestResolver(client);
        var files = await resolver.GetFilesFromManifest("https://example.invalid/java", CancellationToken.None);

        Assert.Equal("bin", files.First().Name);
        Assert.Equal(["bin", "bin/java"], files.Select(file => file.Name));
    }

    [Fact]
    public async Task AssetFilesCanBeEnumeratedAfterCount()
    {
        const string json = """{"objects":{"sample":{"hash":"abcd","size":4}}}""";
        using var client = new HttpClient(new JsonHandler(json));
        var version = new MinecraftVersion("test")
        {
            AssetIndex = new AssetMetadata { Id = "sample", Url = "https://example.invalid/index" }
        };
        var rules = new RulesEvaluatorContext(new LauncherOSRule(LauncherOSRule.Linux, LauncherOSRule.X64, ""));
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = new MinecraftPath(directory.FullName);
            var files = await new AssetFileExtractor(client).Extract(path, version, rules, CancellationToken.None);

            var count = files.Count();
            Assert.Equal(count, files.Count());
            Assert.Equal("sample", Assert.Single(files).Name);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private sealed class JsonHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
    }
}
