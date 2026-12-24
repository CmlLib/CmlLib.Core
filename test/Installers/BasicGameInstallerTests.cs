using CmlLib.Core.Files;
using CmlLib.Core.Installers;
using CmlLib.Core.Tasks;
using Moq;
using System.IO.Compression;

namespace CmlLib.Core.Test.Installers;

public class BasicGameInstallerTests
{
    [Fact]
    public async Task InstallCopiesBodyWhenResponseAndMetadataOmitLength()
    {
        var payload = "library contents"u8.ToArray();
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionMode.Compress, leaveOpen: true))
            gzip.Write(payload);
        compressed.Position = 0;

        using var content = new StreamContent(new GZipStream(compressed, CompressionMode.Decompress));
        Assert.Null(content.Headers.ContentLength);
        using var client = new HttpClient(new RecordingHandler(content));
        var installer = new BasicGameInstaller(client);
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var file = new GameFile("library")
            {
                Path = Path.Combine(directory.FullName, "library.jar"),
                Url = "https://example.com/library.jar",
                Size = 0
            };
            var progress = new List<ByteProgress>();
            var cancellationToken = TestContext.Current.CancellationToken;

            await installer.Install([file], null, new SyncProgress<ByteProgress>(progress.Add), cancellationToken);

            Assert.Equal(payload, await File.ReadAllBytesAsync(file.Path, cancellationToken));
            Assert.Equal((long)payload.Length, progress.Last().ProgressedBytes);
        }
        finally
        {
            directory.Delete(true);
        }
    }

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

    private sealed class RecordingHandler(HttpContent? content = null) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage { Content = content ?? new StringContent("data") });
        }
    }
}
