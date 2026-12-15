using CmlLib.Core.FileExtractors;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class JavaFileExtractorTests
{
    private readonly MinecraftPath path = new() { Runtime = Path.GetFullPath("runtime") };
    private readonly RulesEvaluatorContext windows = new(
        new LauncherOSRule(LauncherOSRule.Windows, LauncherOSRule.X86, ""));

    [Theory]
    [InlineData("java-runtime-delta")]
    [InlineData("")]
    public async Task unavailable_declared_runtime_never_downloads_legacy(string component)
    {
        var handler = new RuntimeHandler();
        using var client = new HttpClient(handler);
        var extractor = new JavaFileExtractor(client, new MinecraftJavaPathResolver(path));
        var version = new MinecraftVersion("1.21.1") { JavaVersion = new JavaVersion(component, "21") };

        var error = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await extractor.Extract(path, version, windows, CancellationToken.None));

        Assert.Contains("windows-x86", error.Message);
        Assert.Contains(component, error.Message);
        Assert.False(handler.RequestedLegacy);
    }

    [Fact]
    public async Task undeclared_runtime_uses_legacy_directory()
    {
        using var client = new HttpClient(new RuntimeHandler());
        var extractor = new JavaFileExtractor(client, new MinecraftJavaPathResolver(path));

        var files = await extractor.Extract(path, new MinecraftVersion("old"), windows, CancellationToken.None);

        Assert.Equal(Path.Combine(path.Runtime, "windows-x86", "jre-legacy", "bin", "javaw.exe"),
            Assert.Single(files).Path);
    }

    private sealed class RuntimeHandler : HttpMessageHandler
    {
        public bool RequestedLegacy { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string json;
            if (request.RequestUri!.AbsolutePath == "/legacy")
            {
                RequestedLegacy = true;
                json = """{"files":{"bin/javaw.exe":{"type":"file"}}}""";
            }
            else
            {
                json = """
                    {"windows-x86":{"jre-legacy":[{"manifest":{"url":"https://example.test/legacy"}}]}}
                    """;
            }

            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
        }
    }
}
