using System.Reflection;
using System.Text;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ModLoaders.QuiltMC;

namespace CmlLib.Core.Test;

public class LoaderProfileTests
{
    private const string Profile = """{ "id": "upstream", "inheritsFrom": "game" }""";

    [Theory]
    [InlineData(typeof(FabricInstaller))]
    [InlineData(typeof(QuiltInstaller))]
    public void OnlyCustomNamesProduceObsoleteWarnings(Type installer)
    {
        var overloads = installer.GetMethods().Where(method => method.Name == "Install");
        foreach (var method in overloads)
        {
            var obsolete = method.GetCustomAttribute<ObsoleteAttribute>();
            if (method.GetParameters().Any(parameter => parameter.Name == "versionName"))
            {
                Assert.NotNull(obsolete);
                Assert.False(obsolete.IsError);
            }
            else
                Assert.Null(obsolete);
        }
    }

    [Theory]
    [InlineData("Fabric")]
    [InlineData("Quilt")]
    public async Task InstallPreservesProfileBytesForDefaultAndCustomNames(string loader)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = new MinecraftPath(directory.FullName);
            using var client = new HttpClient(new ProfileHandler());
            var fabric = new FabricInstaller(client);
            var quilt = new QuiltInstaller(client);

            async Task Check(Task<string> install, string name)
            {
                Assert.Equal(name, await install);
                var bytes = await File.ReadAllBytesAsync(
                    path.GetVersionJsonPath(name), TestContext.Current.CancellationToken);
                Assert.Equal(Encoding.UTF8.GetBytes(Profile), bytes);
            }

            if (loader == "Fabric")
            {
                var name = FabricInstaller.GetVersionName("game", "1");
                await Check(fabric.Install("game", path), name);
                await Check(fabric.Install("game", "1", path), name);
#pragma warning disable CS0618 // Exercise the legacy public overloads.
                await Check(fabric.Install("game", path, "pack-a"), "pack-a");
                await Check(fabric.Install("game", "1", path, "pack-b"), "pack-b");
#pragma warning restore CS0618
            }
            else
            {
                var name = QuiltInstaller.GetVersionName("game", "1");
                await Check(quilt.Install("game", path), name);
                await Check(quilt.Install("game", "1", path), name);
#pragma warning disable CS0618 // Exercise the legacy public overloads.
                await Check(quilt.Install("game", path, "pack-a"), "pack-a");
                await Check(quilt.Install("game", "1", path, "pack-b"), "pack-b");
#pragma warning restore CS0618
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
            var content = Profile;
            if (!request.RequestUri!.AbsolutePath.EndsWith("/profile/json"))
                content = """[{"loader":{"version":"1"}}]""";

            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(content) });
        }
    }
}
