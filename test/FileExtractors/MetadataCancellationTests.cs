using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class MetadataCancellationTests
{
    [Theory]
    [InlineData("assets", false)]
    [InlineData("assets", true)]
    [InlineData("java", false)]
    [InlineData("java", true)]
    public async Task CancelPendingMetadataRequest(string metadata, bool readingBody)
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
            using var client = new HttpClient(new Handler(pending, readingBody));
            using var cancellation = new CancellationTokenSource();
            IFileExtractor extractor;
            if (metadata == "java")
                extractor = new JavaFileExtractor(client, new MinecraftJavaPathResolver(path));
            else
                extractor = new AssetFileExtractor(client);

            var testToken = TestContext.Current.CancellationToken;
            var extraction = extractor.Extract(path, version, rules, cancellation.Token).AsTask();
            await pending.Task.WaitAsync(TimeSpan.FromSeconds(5), testToken);
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => extraction.WaitAsync(TimeSpan.FromSeconds(5), testToken));
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task CompleteCopiesOnlyRemainingBytesAfterPartialRead()
    {
        var writer = new MemoryStream();
        using var pipe = new PipedStream(new MemoryStream([1, 2, 3]), writer);
        Assert.Equal(1, pipe.ReadByte());
        Assert.Equal(0, pipe.Read([], 0, 0));

        await pipe.CompleteAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new byte[] { 1, 2, 3 }, writer.ToArray());
    }

    [Fact]
    public async Task CompleteSkipsCopyAfterEndOfStream()
    {
        var source = new MemoryStream([1]);
        var writer = new MemoryStream();
        using var pipe = new PipedStream(source, writer);
        var token = TestContext.Current.CancellationToken;
        var buffer = new byte[1];
        Assert.Equal(1, await pipe.ReadAsync(buffer, token));
        Assert.Equal(0, await pipe.ReadAsync(buffer, token));
        source.Dispose();

        await pipe.CompleteAsync(token);

        Assert.Equal(new byte[] { 1 }, writer.ToArray());
    }

    [Fact]
    public async Task CancelPendingCompletion()
    {
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        var writer = new MemoryStream();
        using var pipe = new PipedStream(new PendingStream(pending), writer);
        var token = TestContext.Current.CancellationToken;

        var completion = pipe.CompleteAsync(cancellation.Token);
        await pending.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => completion.WaitAsync(TimeSpan.FromSeconds(5), token));
        Assert.Equal(0, writer.Length);
    }

    [Fact]
    public void ClosingPipeLeavesUnreadBytesAndClosesBothStreams()
    {
        var source = new MemoryStream([1, 2]);
        var writer = new MemoryStream();
        using (var pipe = new PipedStream(source, writer))
            Assert.Equal(1, pipe.ReadByte());

        Assert.False(source.CanRead);
        Assert.False(writer.CanWrite);
        Assert.Equal(new byte[] { 1 }, writer.ToArray());
    }

    [Fact]
    public void ClosingPipeClosesWriterWhenSourceDisposalFails()
    {
        var writer = new MemoryStream();
        var pipe = new PipedStream(new ThrowingStream(), writer);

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

    private sealed class Handler(TaskCompletionSource pending, bool readingBody) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (!readingBody)
            {
                pending.SetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return new HttpResponseMessage { Content = new StreamContent(new PendingStream(pending)) };
        }
    }

    private sealed class PendingStream(TaskCompletionSource pending) : MemoryStream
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
