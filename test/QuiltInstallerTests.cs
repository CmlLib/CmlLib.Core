using CmlLib.Core.ModLoaders.QuiltMC;

namespace CmlLib.Core.Test;

public class QuiltInstallerTests
{
    [Fact]
    public async Task DiscoveryAndProfileUseConfiguredHost()
    {
        var handler = new RecordingHandler();
        using var client = new HttpClient(handler);
        var installer = new QuiltInstaller(client, "https://example.org");

        await installer.GetLoaders("1.20.1");
        using var profile = await installer.GetProfileJson("1.20.1", "0.26.3");

        Assert.Equal(
            [
                "https://example.org/v3/versions/loader/1.20.1",
                "https://example.org/v3/versions/loader/1.20.1/0.26.3/profile/json"
            ],
            handler.Urls);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Urls.Add(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage
            {
                Content = new StringContent("[]")
            });
        }
    }
}
