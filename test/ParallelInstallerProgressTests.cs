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
        var files = Enumerable.Range(1, 6).Select(index => new GameFile(index.ToString())
        {
            Path = Guid.NewGuid().ToString(),
            Url = "https://example.invalid/file",
            Size = 1
        });
        var reports = new List<ByteProgress>();
        var progress = new InlineProgress(value =>
        {
            reports.Add(value);
            if (value.ProgressedBytes > 0 && value.TotalBytes < 6)
                installer.Release.TrySetResult();
        });

        await installer.Install(files, null, progress, timeout.Token);

        Assert.True(installer.Release.Task.IsCompletedSuccessfully);
        Assert.Equal(new ByteProgress(6, 6), reports.Last());
    }

    [Fact]
    public async Task EmptyBatchReportsZeroRatio()
    {
        using var client = new HttpClient();
        var installer = new ParallelGameInstaller(1, 1, 1, client);
        var reports = new List<ByteProgress>();

        await installer.Install([], null, new InlineProgress(reports.Add), CancellationToken.None);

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

    private sealed class InlineProgress(Action<ByteProgress> report) : IProgress<ByteProgress>
    {
        public void Report(ByteProgress value) => report(value);
    }

    private sealed class GatedInstaller(HttpClient client) : ParallelGameInstaller(1, 1, 1, client)
    {
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task Download(
            GameFile file,
            IProgress<ByteProgress>? progress,
            CancellationToken cancellationToken)
        {
            if (file.Name == "2")
                await Release.Task.WaitAsync(cancellationToken);

            progress!.Report(new ByteProgress(file.Size, file.Size));
        }
    }
}
