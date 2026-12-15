using System.Net;
using CmlLib.Core.VersionMetadata;

namespace CmlLib.Core.Test.VersionMetadata;

public class ProfileReuseTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();

    [Theory]
    [InlineData("matching")]
    [InlineData("modified")]
    [InlineData("other-root")]
    [InlineData("no-hash")]
    public async Task reuse_only_a_verified_profile_in_the_requested_root(string scenario)
    {
        var token = TestContext.Current.CancellationToken;
        var path = new MinecraftPath(directory.FullName);
        var handler = new ProfileHandler();
        using var client = new HttpClient(handler);
        var model = new JsonVersionMetadataModel
        {
            Id = "sample",
            Url = "https://example.org/profile",
            Sha1 = "351a444a95fc9c07b0b13c0c7f4d7b33ed197c6b"
        };
        if (scenario == "no-hash")
            model.Sha1 = null;

        var metadata = new MojangVersionMetadata(model, client);
        var versions = new VersionMetadataCollection([metadata], null, null);
        await versions.GetAndSaveVersionAsync("sample", path, token);

        if (scenario == "modified")
            await File.WriteAllTextAsync(path.GetVersionJsonPath("sample"), "{}", token);
        if (scenario == "other-root")
            path = new MinecraftPath(Path.Combine(directory.FullName, "other"));

        if (scenario == "matching")
        {
            var version = await versions.GetAndSaveVersionAsync("sample", path, token);
            Assert.Equal("sample", version.Id);
            Assert.Equal(1, handler.Requests);
        }
        else
        {
            await Assert.ThrowsAsync<HttpRequestException>(() =>
                versions.GetAndSaveVersionAsync("sample", path, token));
            Assert.Equal(2, handler.Requests);
        }
    }

    public void Dispose() => directory.Delete(true);

    private sealed class ProfileHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (Requests > 1)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"id\":\"sample\"}\n")
            });
        }
    }
}
