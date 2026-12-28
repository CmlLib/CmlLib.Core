using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class InheritedProfileTests
{
    [Theory]
    [InlineData(null, "delta")]
    [InlineData("gamma", "gamma")]
    public async Task ExtractJavaUsesNearestDeclaredRuntime(string? local, string expected)
    {
        var parent = new MinecraftVersion("base") { JavaVersion = new JavaVersion("delta") };
        var child = new MinecraftVersion("mod") { ParentVersion = parent };
        if (local != null)
            child.JavaVersion = new JavaVersion(local);

        var path = new MinecraftPath(Path.GetFullPath("game"));
        var rules = new RulesEvaluatorContext(new LauncherOSRule(LauncherOSRule.Windows, LauncherOSRule.X64, ""));
        using var http = new HttpClient(new ManifestHandler());
        var resolver = new MinecraftJavaPathResolver(path);
        var extractor = new JavaFileExtractor(http, resolver);
        var token = TestContext.Current.CancellationToken;

        var files = (await extractor.Extract(path, child, rules, token)).ToArray();
        Assert.Equal(resolver.GetJavaBinaryPath(new JavaVersion(expected), rules), Assert.Single(files).Path);

        if (local == null)
        {
            var parentFiles = await extractor.Extract(path, parent, rules, token);
            Assert.Single(files.Concat(parentFiles).Distinct(GameFilePathComparer.Default));
        }
    }

    private sealed class ManifestHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/runtime" => """
                    {"files":{"bin/javaw.exe":{"type":"file","downloads":{"raw":{"url":"https://example.test/java"}}}}}
                    """,
                _ => """
                    {"windows-x64":{
                      "delta":[{"manifest":{"url":"https://example.test/runtime"}}],
                      "gamma":[{"manifest":{"url":"https://example.test/runtime"}}]}}
                    """
            };
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
        }
    }
}
