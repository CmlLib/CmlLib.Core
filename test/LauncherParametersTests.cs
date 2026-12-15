using CmlLib.Core.FileExtractors;
using CmlLib.Core.Java;
using CmlLib.Core.Natives;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;
using Moq;

namespace CmlLib.Core.Test;

public class LauncherParametersTests
{
    [Fact]
    public async Task ReplacementResolverControlsInstallAndLaunchPaths()
    {
        using var client = new HttpClient(new ManifestHandler());
        var parameters = MinecraftLauncherParameters.CreateDefault(new MinecraftPath("original"), client);
        var replacement = new MinecraftJavaPathResolver(new MinecraftPath("replacement"));
        parameters.JavaPathResolver = replacement;
        var launcher = new MinecraftLauncher(parameters)
        {
            RulesContext = new RulesEvaluatorContext(new LauncherOSRule("linux", "64", ""))
        };
        var version = new MinecraftVersion("test") { JavaVersion = new JavaVersion("runtime") };

        var binary = Assert.Single(await launcher.ExtractFiles(version, TestContext.Current.CancellationToken));

        Assert.Equal(replacement.GetJavaBinaryPath(version.JavaVersion, launcher.RulesContext), binary.Path);
        Assert.Equal(launcher.GetJavaPath(version), binary.Path);
    }

    [Fact]
    public async Task ReplacementRulesApplyToLibrariesAndNatives()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = new MinecraftPath(directory.FullName);
            var parameters = MinecraftLauncherParameters.CreateDefault(path);
            var evaluator = new Mock<IRulesEvaluator>();
            parameters.RulesEvaluator = evaluator.Object;
            var launcher = new MinecraftLauncher(parameters);
            var version = new MinecraftVersion("test") { LibraryList = [new MLibrary("example:test:1")] };
            var library = launcher.FileExtractors.OfType<LibraryFileExtractor>().Single();

            Assert.Empty(await library.Extract(path, version, launcher.RulesContext, TestContext.Current.CancellationToken));
            launcher.NativeLibraryExtractor.Extract(path, version, launcher.RulesContext);

            evaluator.Verify(e => e.Match(version.LibraryList[0].Rules, launcher.RulesContext), Times.Exactly(2));
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void ExplicitExtractorsSurviveDependencyChanges()
    {
        var parameters = MinecraftLauncherParameters.CreateDefault();
        var files = new FileExtractorCollection { new JavaFileExtractor(parameters.HttpClient, parameters.JavaPathResolver!) };
        var natives = new NativeLibraryExtractor(parameters.RulesEvaluator!);
        parameters.FileExtractors = files;
        parameters.NativeLibraryExtractor = natives;
        parameters.JavaPathResolver = new MinecraftJavaPathResolver(new MinecraftPath("replacement"));
        parameters.RulesEvaluator = new RulesEvaluator();

        var launcher = new MinecraftLauncher(parameters);

        Assert.Same(files, launcher.FileExtractors);
        Assert.Same(natives, launcher.NativeLibraryExtractor);
    }

    [Fact]
    public void RebindingPreservesCollectionEditsAndEarlierLaunchers()
    {
        var parameters = MinecraftLauncherParameters.CreateDefault();
        var files = parameters.FileExtractors!;
        files.Remove(files.OfType<ClientFileExtractor>().Single());
        var custom = new JavaFileExtractor(parameters.HttpClient, parameters.JavaPathResolver!);
        files.Insert(0, custom);
        var original = new MinecraftLauncher(parameters);
        var java = files.OfType<JavaFileExtractor>().Last();
        java.JavaManifestServer = "https://example.org/index";
        parameters.JavaPathResolver = new MinecraftJavaPathResolver(new MinecraftPath("replacement"));

        var updated = new MinecraftLauncher(parameters);

        Assert.Same(custom, updated.FileExtractors[0]);
        Assert.Empty(updated.FileExtractors.OfType<ClientFileExtractor>());
        Assert.Same(java, original.FileExtractors.Last());
        var rebound = Assert.IsType<JavaFileExtractor>(updated.FileExtractors.Last());
        Assert.NotSame(java, rebound);
        Assert.Equal(java.JavaManifestServer, rebound.JavaManifestServer);
    }

    private sealed class ManifestHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/files" => """{"files":{"bin/java":{"type":"file"}}}""",
                _ => """{"linux":{"runtime":[{"manifest":{"url":"https://example.org/files"}}]}}"""
            };
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
        }
    }
}
