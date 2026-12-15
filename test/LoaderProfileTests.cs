using System.Text.Json.Nodes;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ModLoaders.QuiltMC;
using CmlLib.Core.VersionLoader;

namespace CmlLib.Core.Test;

public class LoaderProfileTests
{
    private const string Profile = """
        {
            "id": "upstream",
            "inheritsFrom": "game",
            "mainClass": "loader.Main",
            "libraries": [{"name": "example:loader:1"}],
            "extra": {"id": "nested"}
        }
        """;

    [Theory]
    [InlineData("Fabric")]
    [InlineData("Quilt")]
    public async Task AliasesHaveSeparateNativePathsAndInheritTheSameJar(string loader)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var token = TestContext.Current.CancellationToken;
            var path = new MinecraftPath(directory.FullName);
            var parent = path.GetVersionJsonPath("game");
            Directory.CreateDirectory(Path.GetDirectoryName(parent)!);
            await File.WriteAllTextAsync(parent, """
                {
                    "id": "game",
                    "downloads": {"client": {"url": "https://example.test/game.jar"}},
                    "jar": "client"
                }
                """, token);

            using var client = new HttpClient(new ProfileHandler());
            Func<string, Task<string>> install = loader switch
            {
                "Fabric" => name => new FabricInstaller(client).Install("game", "1", path, name),
                "Quilt" => name => new QuiltInstaller(client).Install("game", "1", path, name),
                _ => throw new ArgumentException(nameof(loader))
            };

            string[] aliases = ["pack-a", "pack-b"];
            foreach (var alias in aliases)
                Assert.Equal(alias, await install(alias));

            var versions = await new LocalJsonVersionLoader(path).GetVersionMetadatasAsync(token);
            var nativePaths = new HashSet<string>();
            foreach (var alias in aliases)
            {
                var saved = JsonNode.Parse(await File.ReadAllTextAsync(path.GetVersionJsonPath(alias), token));
                var expected = JsonNode.Parse(Profile)!;
                expected["id"] = alias;
                Assert.True(JsonNode.DeepEquals(expected, saved));

                var version = await versions.GetVersionAsync(alias, token);
                Assert.Equal(alias, version.Id);
                Assert.Equal("client", version.MainJarId);
                Assert.True(nativePaths.Add(path.GetNativePath(version.Id)));
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class ProfileHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(Profile) });
        }
    }
}
