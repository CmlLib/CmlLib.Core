using System.Text.Json;
using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class MetadataCancellationTests
{
    public enum Metadata
    {
        Assets,
        Java
    }

    public enum RequestStage
    {
        Headers,
        OpenStream,
        ReadBody
    }

    [Theory]
    [InlineData(Metadata.Assets, RequestStage.Headers)]
    [InlineData(Metadata.Assets, RequestStage.OpenStream)]
    [InlineData(Metadata.Assets, RequestStage.ReadBody)]
    [InlineData(Metadata.Java, RequestStage.Headers)]
    [InlineData(Metadata.Java, RequestStage.OpenStream)]
    [InlineData(Metadata.Java, RequestStage.ReadBody)]
    public async Task CancelPendingMetadataRequest(Metadata metadata, RequestStage stage)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = new MinecraftPath(directory.FullName);
            var version = new MinecraftVersion("test")
            {
                AssetIndex = new AssetMetadata { Id = "sample", Url = "https://example.invalid/index" }
            };
            var rules = new RulesEvaluatorContext(new LauncherOSRule(LauncherOSRule.Linux, LauncherOSRule.X64, ""));
            var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var client = new HttpClient(new Handler(pending, stage));
            using var cancellation = new CancellationTokenSource();
            IFileExtractor extractor;
            if (metadata == Metadata.Java)
                extractor = new JavaFileExtractor(client, new MinecraftJavaPathResolver(path));
            else
                extractor = new AssetFileExtractor(client);

            var extraction = extractor.Extract(path, version, rules, cancellation.Token).AsTask();
            await AssertPendingCancellation(extraction, pending.Task, cancellation);
            if (metadata == Metadata.Assets && stage == RequestStage.ReadBody)
                Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(path.GetIndexFilePath("sample")));
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void ClosingPipeAfterParseFailureCopiesRemainingBytes()
    {
        var writer = new MemoryStream();
        Assert.ThrowsAny<JsonException>(() =>
        {
            using var pipe = new PipedStream(new MemoryStream([1, 2, 3]), writer, writeToEndOnClose: true);
            var prefix = new byte[1];
            Assert.Equal(1, pipe.Read(prefix, 0, 1));
            Assert.Equal(0, pipe.Read([], 0, 0));
            using var document = JsonDocument.Parse(prefix);
        });

        Assert.Equal(new byte[] { 1, 2, 3 }, writer.ToArray());
    }

    [Fact]
    public async Task ClosingPipeSkipsCopyAfterEndOfStream()
    {
        var source = new MemoryStream([1]);
        var writer = new MemoryStream();
        using (var pipe = new PipedStream(source, writer, writeToEndOnClose: true))
        {
            var token = TestContext.Current.CancellationToken;
            var buffer = new byte[1];
            Assert.Equal(1, await pipe.ReadAsync(buffer, token));
            Assert.Equal(0, await pipe.ReadAsync(buffer, token));
            source.Dispose();
        }

        Assert.Equal(new byte[] { 1 }, writer.ToArray());
    }

    [Fact]
    public void ClosingPipeClosesBothStreamsWhenCopyFails()
    {
        var source = new MemoryStream([1, 2]);
        var writer = new MemoryStream(new byte[1]);
        var pipe = new PipedStream(source, writer, writeToEndOnClose: true);

        Assert.Throws<NotSupportedException>(() => pipe.Dispose());
        Assert.False(source.CanRead);
        Assert.False(writer.CanWrite);
        pipe.Dispose();
    }

    private static async Task AssertPendingCancellation(
        Task operation, Task pending, CancellationTokenSource cancellation)
    {
        var timeout = TimeSpan.FromSeconds(5);
        var testToken = TestContext.Current.CancellationToken;
        await pending.WaitAsync(timeout, testToken);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation)
            .WaitAsync(timeout, testToken);
    }

    [Fact]
    public void ClosingPipeLeavesUnreadBytesAndClosesBothStreams()
    {
        var source = new MemoryStream([1, 2]);
        var writer = new MemoryStream();
        using (var pipe = new PipedStream(source, writer, writeToEndOnClose: false))
            Assert.Equal(1, pipe.ReadByte());

        Assert.False(source.CanRead);
        Assert.False(writer.CanWrite);
        Assert.Equal(new byte[] { 1 }, writer.ToArray());
    }

    [Fact]
    public void ClosingPipeClosesWriterWhenSourceDisposalFails()
    {
        var writer = new MemoryStream();
        var pipe = new PipedStream(new ThrowingStream(), writer, writeToEndOnClose: true);

        Assert.Throws<IOException>(() => pipe.Dispose());
        Assert.False(writer.CanWrite);
    }

    private sealed class ThrowingStream : MemoryStream
    {
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                throw new IOException();
        }
    }

    private sealed class Handler(TaskCompletionSource pending, RequestStage stage) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (stage == RequestStage.Headers)
            {
                pending.SetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            if (stage == RequestStage.OpenStream)
                return new HttpResponseMessage { Content = new PendingContent(pending) };

            return new HttpResponseMessage { Content = new StreamContent(new PendingStream(pending)) };
        }
    }

    private sealed class PendingContent(TaskCompletionSource pending) : ByteArrayContent([])
    {
        protected override async Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken)
        {
            pending.SetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return Stream.Null;
        }
    }

    private sealed class PendingStream(TaskCompletionSource pending) : MemoryStream([1, 2, 3])
    {
        public override Task<int> ReadAsync(
            byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            pending.SetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }
}
