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

        await Assert.ThrowsAsync<FormatException>(() =>
            installer.Install([], null, null, token).AsTask());

        installer.ExcludeFiles = [];
        installer.Resume.SetResult();
        await installer.Install([], null, null, token);
        Assert.False(installer.WasExcluded);
    }

    private static IEnumerable<string> BrokenExclusions()
    {
        yield return "sample";
        throw new FormatException();
    }

    [Fact]
    public async Task OverlappingInstallCannotReplaceProgressHandlers()
    {
        using var client = new HttpClient();
        var token = TestContext.Current.CancellationToken;
        var installer = new TestInstaller(client);
        var files = new Counter<InstallerProgressChangedEventArgs>();
        var bytes = new Counter<ByteProgress>();
        var otherFiles = new Counter<InstallerProgressChangedEventArgs>();
        var otherBytes = new Counter<ByteProgress>();

        var active = installer.Install([], files, bytes, token);
        var overlapping = installer.Install([], otherFiles, otherBytes, token);
        installer.Resume.SetResult();

        await active;
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => overlapping.AsTask());
        Assert.Equal("Already installing", error.Message);
        Assert.Equal(1, files.Count);
        Assert.Equal(1, bytes.Count);
        Assert.Equal(0, otherFiles.Count);
        Assert.Equal(0, otherBytes.Count);
    }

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
