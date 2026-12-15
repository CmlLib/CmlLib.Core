using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Installers;
using CmlLib.Core.Natives;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;
using CmlLib.Core.VersionLoader;
using Moq;

namespace CmlLib.Core.Test.ProcessBuilder;

public class LaunchFeatureTests
{
    [Fact]
    public async Task CombinedLaunchUsesSameFeaturesForFilesNativesAndClasspath()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = new MinecraftPath(directory.FullName);
            var profile = Directory.CreateDirectory(Path.Combine(path.Versions, "example"));
            File.WriteAllText(Path.Combine(profile.FullName, "example.json"), """
                {"id":"example","mainClass":"example.Main","libraries":[
                  {"name":"example:optional:1","downloads":{"artifact":{"size":7}},
                   "rules":[{"action":"allow","features":{"optional":true,"is_demo_user":true}}]}
                ]}
                """);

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
            Assert.Empty(launcher.RulesContext.Features);
            Assert.Empty(await launcher.ExtractFiles("example", cancellationToken));
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
