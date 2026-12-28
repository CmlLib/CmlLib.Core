using CmlLib.Core.FileExtractors;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Test.Fixtures;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class InheritedProfileTests
{
    [Theory]
    [InlineData(null, "delta")]
    [InlineData("gamma", "gamma")]
    public async Task ExtractJavaUsesNearestDeclaredRuntime(string? local, string expected)
    {
        var parent = new MinecraftVersion("base") { JavaVersion = new("delta") };
        var child = new MinecraftVersion("mod") { ParentVersion = parent };
        if (local != null)
            child.JavaVersion = new(local);

        using var http = new HttpClient(new AotJsonScenarios.JsonHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/runtime" => """{"files":{"bin/javaw.exe":{"type":"file"}}}""",
            _ => $$$"""{"windows-x64":{"{{{expected}}}":[{"manifest":{"url":"https://example.test/runtime"}}]}}"""
        }));
        var path = new MinecraftPath(Path.GetFullPath("game"));
        var extractor = new JavaFileExtractor(http, new MinecraftJavaPathResolver(path));
        var rules = new RulesEvaluatorContext(new LauncherOSRule("windows", "64", ""));

        var files = await extractor.Extract(path, child, rules, TestContext.Current.CancellationToken);
        Assert.Single(files);
    }
}
