using System.Text.Json;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ModLoaders.QuiltMC;

namespace CmlLib.Core.Test;

public class LoaderProfileWriteTests
{
    [Theory]
    [InlineData("Fabric")]
    [InlineData("Quilt")]
    public async Task ReinstallPublishesOnlyCompleteProfiles(string loader)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = new MinecraftPath(directory.FullName);
            var file = path.GetVersionJsonPath("local");
            var token = TestContext.Current.CancellationToken;

            async Task Install(HttpContent content)
            {
                using var client = new HttpClient(new ProfileHandler(content));
                if (loader == "Fabric")
                    await new FabricInstaller(client).Install("game", "1", path, "local");
                else
                    await new QuiltInstaller(client).Install("game", "1", path, "local");
            }

            await Install(new StringContent("""{"id":"local","mainClass":"Old"}"""));
            var original = await File.ReadAllBytesAsync(file, token);

            await Assert.ThrowsAsync<IOException>(() => Install(new StreamContent(new InterruptedStream())));
            Assert.Equal(original, await File.ReadAllBytesAsync(file, token));

            await Assert.ThrowsAnyAsync<JsonException>(() => Install(new StringContent("{\"id\":")));
            Assert.Equal(original, await File.ReadAllBytesAsync(file, token));
            Assert.Equal(file, Assert.Single(Directory.GetFiles(Path.GetDirectoryName(file)!)));

            await Install(new StringContent("""{"id":"local","mainClass":"New"}"""));
            using var saved = JsonDocument.Parse(await File.ReadAllBytesAsync(file, token));
            Assert.Equal("New", saved.RootElement.GetProperty("mainClass").GetString());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class ProfileHandler(HttpContent content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage { Content = content });
        }
    }

    private sealed class InterruptedStream() : MemoryStream("{\"id\":"u8.ToArray())
    {
        public override async Task CopyToAsync(Stream destination, int bufferSize, CancellationToken token)
        {
            await base.CopyToAsync(destination, bufferSize, token);
            throw new IOException("Interrupted download");
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default)
        {
            if (Position == Length)
                throw new IOException("Interrupted download");

            return base.ReadAsync(buffer, token);
        }
    }
}
