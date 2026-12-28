using System.Text.Json;
using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Installers;
using CmlLib.Core.Java;
using CmlLib.Core.Natives;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;
using CmlLib.Core.VersionLoader;
using Moq;

namespace CmlLib.Core.Test.ProcessBuilder;

public class LaunchFeatureTests
{
    private const string Profile = """
        {"id":"example","mainClass":"example.Main","libraries":[
          {"name":"example:optional:1","downloads":{"artifact":{"size":7}},
           "rules":[{"action":"allow","features":{"base":true,"optional":true,"is_demo_user":true}}]}
        ]}
        """;

    [Fact]
    public async Task CombinedLaunchUsesSameFeaturesForFilesNativesAndClasspath()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = new MinecraftPath(directory.FullName);
            var profile = Directory.CreateDirectory(Path.Combine(path.Versions, "example"));
            File.WriteAllText(Path.Combine(profile.FullName, "example.json"), Profile);

            var installer = new Mock<IGameInstaller>();
            var natives = new Mock<INativeLibraryExtractor>();
            var parameters = MinecraftLauncherParameters.CreateDefault(path);
            parameters.VersionLoader = new LocalJsonVersionLoader(path);
            parameters.GameInstaller = installer.Object;
            parameters.NativeLibraryExtractor = natives.Object;
            parameters.FileExtractors = new FileExtractorCollection
            {
                new LibraryFileExtractor(JsonVersionParserOptions.ClientSide, parameters.RulesEvaluator!)
            };
            var launcher = new MinecraftLauncher(parameters);
            launcher.RulesContext = new RulesEvaluatorContext(LauncherOSRule.Current, ["base"]);
            var original = launcher.RulesContext;
            var enumerations = 0;
            IEnumerable<string> launchFeatures()
            {
                enumerations++;
                yield return "optional";
            }

            var option = new MLaunchOption { JavaPath = "java", Features = launchFeatures(), IsDemo = true };
            var cancellationToken = TestContext.Current.CancellationToken;

            using var process = await launcher.InstallAndBuildProcessAsync("example", option, cancellationToken);

            installer.Verify(i => i.Install(
                It.Is<IEnumerable<GameFile>>(files => files.Any(file => file.Name == "example:optional:1")),
                It.IsAny<IProgress<InstallerProgressChangedEventArgs>>(),
                It.IsAny<IProgress<ByteProgress>>(), It.IsAny<CancellationToken>()));
            natives.Verify(n => n.Extract(path, It.IsAny<IVersion>(),
                It.Is<RulesEvaluatorContext>(c => c.Features.Contains("optional") && c.Features.Contains("is_demo_user"))));
            Assert.Contains("optional-1.jar", process.StartInfo.Arguments);
            Assert.Equal(1, enumerations);
            Assert.Same(original, launcher.RulesContext);
            Assert.Equal(["base"], launcher.RulesContext.Features);
            Assert.Empty(await launcher.ExtractFiles("example", cancellationToken));
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void DirectBuilderUsesOnlyTheSuppliedContext()
    {
        using var version = new JsonVersion(JsonDocument.Parse(Profile), new JsonVersionParserOptions());
        var option = new MLaunchOption
        {
            StartVersion = version,
            Path = new MinecraftPath(Directory.GetCurrentDirectory()),
            JavaPath = "java",
            Features = ["optional"],
            IsDemo = true
        };
        var evaluator = new RulesEvaluator();
        var context = new RulesEvaluatorContext(LauncherOSRule.Current, ["base"]);
        var plain = new MinecraftProcessBuilder(evaluator, context, option);
        var merged = new MinecraftProcessBuilder(evaluator, option.CreateRulesContext(context), option);

        Assert.DoesNotContain("optional-1.jar", plain.BuildArguments());
        using var process = merged.CreateProcess();
        Assert.Contains("optional-1.jar", process.StartInfo.Arguments);
    }

    [Theory]
    [InlineData("null", "optional-default")]
    [InlineData("""{"component":"runtime"}""", "optional-runtime")]
    public void JavaLookupUsesLaunchFeatures(string javaVersion, string expected)
    {
        using var version = new JsonVersion(JsonDocument.Parse($$"""
            {"id":"example","mainClass":"example.Main","javaVersion":{{javaVersion}}}
            """), new JsonVersionParserOptions());
        var resolver = new Mock<IJavaPathResolver>();
        resolver.Setup(r => r.GetJavaBinaryPath(It.IsAny<JavaVersion>(), It.IsAny<RulesEvaluatorContext>()))
            .Returns((JavaVersion java, RulesEvaluatorContext context) =>
                (context.Features.SingleOrDefault() ?? "base") + "-" + java.Component);
        resolver.Setup(r => r.GetDefaultJavaBinaryPath(It.IsAny<RulesEvaluatorContext>()))
            .Returns((RulesEvaluatorContext context) =>
                (context.Features.SingleOrDefault() ?? "base") + "-default");
        var parameters = MinecraftLauncherParameters.CreateDefault(new MinecraftPath(Directory.GetCurrentDirectory()));
        parameters.JavaPathResolver = resolver.Object;
        var launcher = new MinecraftLauncher(parameters);
        var option = new MLaunchOption { Features = ["optional"], NativesDirectory = "natives" };

        using var process = launcher.BuildProcess(version, option);

        Assert.Equal(expected, process.StartInfo.FileName);
        Assert.Equal("base-default", launcher.GetDefaultJavaPath());
        if (version.JavaVersion != null)
            Assert.Equal("base-runtime", launcher.GetJavaPath(version));
    }
}
