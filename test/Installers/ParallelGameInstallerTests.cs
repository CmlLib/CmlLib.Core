using CmlLib.Core.Files;
using CmlLib.Core.Installers;

namespace CmlLib.Core.Test.Installers;

public class ParallelGameInstallerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task CancellationStopsEnumerationBeforeSkippingDuplicates()
    {
        using var client = new HttpClient();
        using var cancellation = new CancellationTokenSource();
        var installer = new ControlledInstaller(client) { FailDownloads = false };
        installer.ReleaseDownloads.SetResult();
        var queued = 0;
        var progress = new SyncProgress<InstallerProgressChangedEventArgs>(e =>
        {
            if (e.EventType == InstallerEventType.Queued)
                queued++;
        });
        var advancedPastDuplicate = false;

        IEnumerable<GameFile> files()
        {
            var first = createFiles(1).Single();
            yield return first;
            cancellation.Cancel();
            yield return first;
            advancedPastDuplicate = true;
            yield return createFiles(1).Single();
        }

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            installer.Install(files(), progress, null, cancellation.Token).AsTask());

        Assert.False(advancedPastDuplicate);
        Assert.Equal(1, queued);
    }

    [Fact]
    public async Task DownloadFailureCancelsSiblingAndPreservesOriginalError()
    {
        using var client = new HttpClient();
        using var timeout = new CancellationTokenSource(Timeout);
        var installer = new FailingInstaller(client);

        var actual = await Assert.ThrowsAsync<IOException>(() =>
            installer.Install(createFiles(50), null, null, timeout.Token).AsTask());

        Assert.Same(installer.Failure, actual);
        Assert.True(installer.SiblingCanceled);
        Assert.False(timeout.IsCancellationRequested);
    }

    [Fact]
    public async Task CancellationDuringEnqueueWaitsForAllDownloads()
    {
        using var client = new HttpClient();
        using var cancellation = new CancellationTokenSource();
        var installer = new ControlledInstaller(client);
        var installation = installer.Install(createFiles(50), null, null, cancellation.Token).AsTask();

        await installer.DownloadsStarted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        cancellation.Cancel();
        try
        {
            await assertWaitingForDownloads(installation);
        }
        finally
        {
            installer.ReleaseDownloads.TrySetResult();
        }

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => installation.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.Equal(2, installer.FinishedDownloads);
        await installer.Install(Array.Empty<GameFile>(), null, null, CancellationToken.None);
    }

    [Fact]
    public async Task DownloadFailureStopsBlockedEnqueueAndPreservesDownloadError()
    {
        using var client = new HttpClient();
        using var cancellation = new CancellationTokenSource();
        var installer = new ControlledInstaller(client);
        var installation = installer.Install(createFiles(50), null, null, cancellation.Token).AsTask();

        await installer.DownloadsStarted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        installer.ReleaseDownloads.TrySetResult();
        try
        {
            await assertDownloadFailure(installer, installation);
        }
        finally
        {
            cancellation.Cancel();
        }
    }

    [Fact]
    public async Task EnumerationFailureWaitsForDownloadsAndPreservesOriginalError()
    {
        using var client = new HttpClient();
        var installer = new ControlledInstaller(client);
        var expected = new InvalidOperationException("File enumeration failed");
        var installation = installer.Install(
            enumerateWithFailure(installer, expected),
            null,
            null,
            CancellationToken.None).AsTask();

        await assertFailureAfterDownloads(installer, installation, expected);
    }

    [Fact]
    public async Task ProgressFailureWaitsForDownloadsAndPreservesOriginalError()
    {
        using var client = new HttpClient();
        var installer = new ControlledInstaller(client);
        var expected = new InvalidOperationException("Progress callback failed");
        var progress = new SyncProgress<ByteProgress>(_ =>
        {
            installer.WaitForDownloadsToStart();
            throw expected;
        });
        var installation = installer.Install(createFiles(2), null, progress, CancellationToken.None).AsTask();

        await assertFailureAfterDownloads(installer, installation, expected);
    }

    [Fact]
    public async Task DownloadFailureWaitsForAllSiblingDownloads()
    {
        using var client = new HttpClient();
        var installer = new ControlledInstaller(client);
        var installation = installer.Install(createFiles(2), null, null, CancellationToken.None).AsTask();

        await installer.DownloadsStarted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        installer.ReleaseDownloads.TrySetResult();

        await assertDownloadFailure(installer, installation);
    }

    [Fact]
    public async Task SuccessfulInstallationCanBeReused()
    {
        using var client = new HttpClient();
        var installer = new ControlledInstaller(client) { FailDownloads = false };
        var installation = installer.Install(createFiles(2), null, null, CancellationToken.None).AsTask();

        await installer.DownloadsStarted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        installer.ReleaseDownloads.TrySetResult();
        await installation.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.Equal(2, installer.FinishedDownloads);
        await installer.Install(Array.Empty<GameFile>(), null, null, CancellationToken.None);
    }

    private static async Task assertDownloadFailure(ControlledInstaller installer, Task installation)
    {
        await Assert.ThrowsAsync<IOException>(() =>
            installation.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.Equal(2, installer.FinishedDownloads);
    }

    private static async Task assertFailureAfterDownloads(
        ControlledInstaller installer,
        Task installation,
        InvalidOperationException expected)
    {
        try
        {
            await installer.DownloadsStarted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
            await assertWaitingForDownloads(installation);
        }
        finally
        {
            installer.ReleaseDownloads.TrySetResult();
        }

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            installation.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.Same(expected, actual);
        Assert.Equal(2, installer.FinishedDownloads);
    }

    private static async Task assertWaitingForDownloads(Task installation)
    {
        // In-flight downloads ignore cancellation until explicitly released.
        var completed = await Task.WhenAny(installation, Task.Delay(100, TestContext.Current.CancellationToken));
        Assert.NotSame(installation, completed);
    }

    private static IEnumerable<GameFile> enumerateWithFailure(
        ControlledInstaller installer,
        Exception exception)
    {
        foreach (var file in createFiles(2))
            yield return file;

        installer.WaitForDownloadsToStart();
        throw exception;
    }

    private static IEnumerable<GameFile> createFiles(int count)
    {
        return Enumerable.Range(0, count)
            .Select(index => new GameFile(index.ToString())
            {
                Path = Path.Combine(Path.GetTempPath(), "cmllib-installer-test", Guid.NewGuid().ToString("N")),
                Url = "https://example.invalid/not-requested",
                Size = 1
            });
    }

    private sealed class FailingInstaller(HttpClient client) : ParallelGameInstaller(1, 2, 2, client)
    {
        private readonly TaskCompletionSource siblingStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public IOException Failure { get; } = new("Download failed");
        public bool SiblingCanceled { get; private set; }

        protected override async Task Download(
            GameFile file,
            IProgress<ByteProgress>? progress,
            CancellationToken cancellationToken)
        {
            if (file.Name == "0")
            {
                await siblingStarted.Task.WaitAsync(cancellationToken);
                throw Failure;
            }

            siblingStarted.SetResult();
            try
            {
                await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                SiblingCanceled = true;
                throw;
            }
        }
    }

    private sealed class ControlledInstaller(HttpClient client) : ParallelGameInstaller(1, 2, 2, client)
    {
        private int startedDownloads;
        private int finishedDownloads;

        public TaskCompletionSource DownloadsStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReleaseDownloads { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int FinishedDownloads => Volatile.Read(ref finishedDownloads);
        public bool FailDownloads { get; init; } = true;

        public void WaitForDownloadsToStart()
        {
            DownloadsStarted.Task
                .WaitAsync(Timeout, TestContext.Current.CancellationToken)
                .GetAwaiter()
                .GetResult();
        }

        protected override async Task Download(
            GameFile file,
            IProgress<ByteProgress>? progress,
            CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref startedDownloads) == 2)
                DownloadsStarted.TrySetResult();

            try
            {
                // Simulate a pending read that can fail after cancellation.
                await ReleaseDownloads.Task;
                if (FailDownloads)
                    throw new IOException($"Download failed: {file.Name}");
            }
            finally
            {
                Interlocked.Increment(ref finishedDownloads);
            }
        }
    }
}
