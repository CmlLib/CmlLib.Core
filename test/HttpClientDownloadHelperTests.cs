using System.Net;
using CmlLib.Core.Internals;

namespace CmlLib.Core.Test;

public class HttpClientDownloadHelperTests
{
    // Issue #229: a library whose metadata omits its size (size 0) served without a
    // Content-Length (chunked, or gzip with automatic decompression) was written as an
    // empty file while the install reported success.
    [Fact]
    public async Task DownloadFileAsync_UnknownSizeWithoutContentLength_CopiesWholeBody()
    {
        var payload = new byte[102400];
        new Random(42).NextBytes(payload);
        using var httpClient = new HttpClient(new StubHandler(payload, contentLength: null));
        using var destination = new MemoryStream();
        var reports = new List<ByteProgress>();

        await HttpClientDownloadHelper.DownloadFileAsync(
            httpClient, "https://example.invalid/library.jar", size: 0, destination,
            new SyncProgress(reports.Add));

        Assert.Equal(payload, destination.ToArray());
        Assert.NotEmpty(reports);
        Assert.Equal(payload.Length, reports[^1].ProgressedBytes);
    }

    [Fact]
    public async Task DownloadFileAsync_KnownSizeWithContentLength_CopiesWholeBody()
    {
        var payload = new byte[102400];
        new Random(42).NextBytes(payload);
        using var httpClient = new HttpClient(new StubHandler(payload, contentLength: payload.Length));
        using var destination = new MemoryStream();
        var reports = new List<ByteProgress>();

        await HttpClientDownloadHelper.DownloadFileAsync(
            httpClient, "https://example.invalid/library.jar", size: payload.Length, destination,
            new SyncProgress(reports.Add));

        Assert.Equal(payload, destination.ToArray());
        Assert.Equal(payload.Length, reports[^1].TotalBytes);
        Assert.Equal(payload.Length, reports[^1].ProgressedBytes);
    }

    [Fact]
    public async Task DownloadFileAsync_UnknownSizeEmptyBody_WritesNothing()
    {
        using var httpClient = new HttpClient(new StubHandler(Array.Empty<byte>(), contentLength: null));
        using var destination = new MemoryStream();

        await HttpClientDownloadHelper.DownloadFileAsync(
            httpClient, "https://example.invalid/empty.jar", size: 0, destination,
            new SyncProgress(_ => { }));

        Assert.Equal(0, destination.Length);
    }

    // Progress<T> posts asynchronously, which would race the assertions.
    private sealed class SyncProgress(Action<ByteProgress> report) : IProgress<ByteProgress>
    {
        public void Report(ByteProgress value) => report(value);
    }

    private sealed class StubHandler(byte[] payload, long? contentLength) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = new ByteArrayContent(payload);
            content.Headers.ContentLength = contentLength;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
