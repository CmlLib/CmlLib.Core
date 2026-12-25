using CmlLib.Core.Files;
using CmlLib.Core.Installers;

namespace CmlLib.Core.Test;

public class ParallelInstallerProgressTests
{
    [Fact]
    public async Task ReportsCompletedBytesWhileProducerIsBlocked()
    {
        using var client = new HttpClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var installer = new GatedInstaller(client);
        var reports = new List<ByteProgress>();
        var progress = new SyncProgress<ByteProgress>(value =>
        {
            reports.Add(value);
            if (value.ProgressedBytes > 0 && value.TotalBytes < 6)
                installer.Release.TrySetResult();
        });

        await installer.Install(createFiles(), null, progress, timeout.Token);

        Assert.True(installer.Release.Task.IsCompletedSuccessfully);
        Assert.Equal(new ByteProgress(6, 6), reports.Last());
    }

    [Fact]
    public async Task ReportsCompletedBytesDuringSynchronousEnumeration()
    {
        using var client = new HttpClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var reported = new ManualResetEventSlim();
        var installer = new GatedInstaller(client);
        var progress = new SyncProgress<ByteProgress>(value =>
        {
            if (value.ProgressedBytes == 1)
                reported.Set();
        });

        IEnumerable<GameFile> enumerateFiles()
        {
            yield return createFiles().First();
            // The first send fits in the queue. Only the iterator holds up production.
            reported.Wait(timeout.Token);
        }

        await installer.Install(enumerateFiles(), null, progress, timeout.Token);

        Assert.True(reported.IsSet);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ProgressFailureStopsBlockedDownloadBeforeReturning(
        bool throwOnCancel,
        bool reportCancellation)
    {
        using var client = new HttpClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var installer = new GatedInstaller(client) { ThrowOnCancel = throwOnCancel };
        Exception expected = new InvalidOperationException("Progress failed");
        if (reportCancellation)
            expected = new OperationCanceledException("Progress canceled");
        var progress = new SyncProgress<ByteProgress>(_ =>
        {
            if (installer.Started.Task.IsCompleted)
                throw expected;
        });

        var error = await Record.ExceptionAsync(() =>
            installer.Install(createFiles(), null, progress, timeout.Token).AsTask());

        Assert.Same(expected, error);
        Assert.True(installer.Stopped.Task.IsCompleted);
        Assert.False(timeout.IsCancellationRequested);
    }

    private static IEnumerable<GameFile> createFiles() =>
        Enumerable.Range(1, 6).Select(index => new GameFile(index.ToString())
        {
            Path = Guid.NewGuid().ToString(),
            Url = "https://example.invalid/file",
            Size = 1
        });

    [Fact]
    public async Task EmptyBatchReportsZeroRatio()
    {
        using var client = new HttpClient();
        var installer = new ParallelGameInstaller(1, 1, 1, client);
        var reports = new List<ByteProgress>();

        await installer.Install([], null, new SyncProgress<ByteProgress>(reports.Add), CancellationToken.None);

        Assert.Equal(0d, reports.Last().ToRatio());
    }

    [Theory]
    [InlineData(0, 5, 0)]
    [InlineData(-1, 5, 0)]
    [InlineData(10, 5, 0.5)]
    public void RatioHandlesUnknownAndKnownTotals(long total, long completed, double expected)
    {
        Assert.Equal(expected, new ByteProgress(total, completed).ToRatio());
    }

    private sealed class GatedInstaller(HttpClient client) : ParallelGameInstaller(1, 1, 1, client)
    {
        public bool ThrowOnCancel { get; init; }
        public TaskCompletionSource Started { get; } = new();
        public TaskCompletionSource Stopped { get; } = new();
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task Download(
            GameFile file,
            IProgress<ByteProgress>? progress,
            CancellationToken cancellationToken)
        {
            if (file.Name == "2")
            {
                var release = Release.Task.WaitAsync(cancellationToken);
                using var registration = cancellationToken.Register(() =>
                {
                    if (ThrowOnCancel)
                        throw new IOException("Cancellation callback failed");
                });
                Started.SetResult();
                try
                {
                    await release;
                }
                finally
                {
                    Stopped.SetResult();
                }
            }

            progress!.Report(new ByteProgress(file.Size, file.Size));
        }
    }
}
