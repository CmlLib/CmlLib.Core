using System.Net;
using CmlLib.Core.VersionLoader;
using CmlLib.Core.VersionMetadata;

namespace CmlLib.Core.Test.VersionLoader;

public class MojangProfileHashTests : IDisposable
{
    private const string Profile = "{\"id\":\"sample\"}\n";
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    private readonly MinecraftPath path;

    public MojangProfileHashTests()
    {
        path = new MinecraftPath(directory.FullName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task reject_mismatched_download_before_returning_or_writing(bool existing)
    {
        var token = TestContext.Current.CancellationToken;
        var file = path.GetVersionJsonPath("sample");
        if (existing)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            await File.WriteAllTextAsync(file, "previous", token);
        }

        using var client = new HttpClient(new ProfileHandler(new string('0', 40)));
        var metadata = await LoadMetadata(client);
        await Assert.ThrowsAsync<InvalidDataException>(() => metadata.GetAndSaveVersionAsync(path, token));
        await Assert.ThrowsAsync<InvalidDataException>(() => metadata.GetVersionAsync(token));
        await Assert.ThrowsAsync<InvalidDataException>(() => metadata.SaveVersionAsync(path, token));

        if (existing)
            Assert.Equal("previous", await File.ReadAllTextAsync(file, token));
        else
            Assert.False(File.Exists(file));
    }

    [Theory]
    [InlineData("351a444a95fc9c07b0b13c0c7f4d7b33ed197c6b")]
    [InlineData(null)]
    public async Task save_profile_with_matching_or_missing_hash(string? hash)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new HttpClient(new ProfileHandler(hash));
        var metadata = await LoadMetadata(client);
        var version = await metadata.GetAndSaveVersionAsync(path, token);

        Assert.Equal("sample", version.Id);
        Assert.Equal(Profile, await File.ReadAllTextAsync(path.GetVersionJsonPath("sample"), token));
    }

    private async Task<IVersionMetadata> LoadMetadata(HttpClient client)
    {
        var loader = new MojangJsonVersionLoaderV2(path, client, "https://example.org/manifest");
        return Assert.Single(await loader.GetVersionMetadatasAsync(TestContext.Current.CancellationToken));
    }

    public void Dispose()
    {
        directory.Delete(true);
    }

    private sealed class ProfileHandler(string? hash) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var json = Profile;
            if (request.RequestUri!.AbsolutePath == "/manifest")
            {
                var digest = "null";
                if (hash != null)
                    digest = $"\"{hash}\"";
                json = $$"""
                    {"versions":[{"id":"sample","url":"https://example.org/profile","sha1":{{digest}}}]}
                    """;
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json)
            });
        }
    }
}
