using CmlLib.Core.Files;
using CmlLib.Core.Installers;
using CmlLib.Core.Tasks;
using Moq;

namespace CmlLib.Core.Test.Installers;

public class BasicGameInstallerTests
{
    [Fact]
    public async Task InstallSkipsDownloadsAndUpdatesForExcludedPaths()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var handler = new RecordingHandler();
            using var client = new HttpClient(handler);
            var update = new Mock<IUpdateTask>();
            var excluded = new GameFile("excluded")
            {
                Path = Path.Combine(directory.FullName, "excluded"),
                Url = "https://example.com/excluded",
                UpdateTask = [update.Object]
            };
            var included = new GameFile("included")
            {
                Path = Path.Combine(directory.FullName, "included"),
                Url = "https://example.com/included",
                UpdateTask = [update.Object]
            };
            var installer = new BasicGameInstaller(client) { ExcludeFiles = [excluded.Path] };

            await installer.Install([excluded, included], null, null, TestContext.Current.CancellationToken);

            Assert.Equal(included.Url, Assert.Single(handler.Requests));
            Assert.False(File.Exists(excluded.Path));
            update.Verify(task => task.Execute(excluded, It.IsAny<CancellationToken>()), Times.Never);
            update.Verify(task => task.Execute(included, It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent("data") });
        }
    }
}
