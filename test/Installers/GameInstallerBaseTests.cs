using CmlLib.Core.Files;
using CmlLib.Core.Installers;

namespace CmlLib.Core.Test.Installers;

public class GameInstallerBaseTests
{
    [Fact]
    public async Task FailedExclusionSetupAllowsRetry()
    {
        using var client = new HttpClient();
        var token = TestContext.Current.CancellationToken;
        var installer = new TestInstaller(client) { ExcludeFiles = BrokenExclusions() };
        installer.Resume.SetResult();

        await Assert.ThrowsAsync<FormatException>(() =>
            installer.Install([], null, null, token).AsTask());

        installer.ExcludeFiles = [];
        await installer.Install([], null, null, token);
        Assert.False(installer.WasExcluded);
    }

    private static IEnumerable<string> BrokenExclusions()
    {
        yield return "sample";
        throw new FormatException();
    }

    [Fact]
    public async Task ConcurrentInstallsReportProgressOnlyToTheAcceptedCaller()
    {
        using var client = new HttpClient();
        var token = TestContext.Current.CancellationToken;
        var installer = new TestInstaller(client);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<Attempt> StartInstall()
        {
            var files = new Counter<InstallerProgressChangedEventArgs>();
            var bytes = new Counter<ByteProgress>();
            await start.Task;
            var install = installer.Install([], files, bytes, token);
            return new Attempt(install.AsTask(), files, bytes);
        }

        var first = StartInstall();
        var second = StartInstall();
        start.SetResult();

        // Keep the accepted install open until both calls have attempted entry.
        var attempts = await Task.WhenAll(first, second);
        installer.Resume.SetResult();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Task.WhenAll(attempts.Select(attempt => attempt.Install)));
        Assert.Equal("Already installing", error.Message);

        var accepted = Assert.Single(attempts, attempt => attempt.Install.IsCompletedSuccessfully);
        var rejected = Assert.Single(attempts, attempt => attempt.Install.IsFaulted);
        Assert.Equal(1, accepted.Files.Count);
        Assert.Equal(1, accepted.Bytes.Count);
        Assert.Equal(0, rejected.Files.Count);
        Assert.Equal(0, rejected.Bytes.Count);
    }

    private sealed record Attempt(
        Task Install,
        Counter<InstallerProgressChangedEventArgs> Files,
        Counter<ByteProgress> Bytes);

    private sealed class Counter<T> : IProgress<T>
    {
        public int Count { get; private set; }

        public void Report(T value) => Count++;
    }

    private sealed class TestInstaller(HttpClient client) : GameInstallerBase(client)
    {
        public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool WasExcluded { get; private set; }

        protected override async ValueTask Install(IEnumerable<GameFile> gameFiles, CancellationToken cancellationToken)
        {
            await Resume.Task;
            WasExcluded = IsExcludedPath("sample");
            FireFileProgress(1, 1, "sample", InstallerEventType.Done);
            FireByteProgress(new ByteProgress(1, 1));
        }
    }
}
