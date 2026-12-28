using System.Diagnostics;
using System.Threading.Tasks.Dataflow;
using CmlLib.Core.Files;

namespace CmlLib.Core.Installers;

public class ParallelGameInstaller : GameInstallerBase
{
    public static ParallelGameInstaller CreateAsCoreCount(HttpClient httpClient)
    {
        // 1 <= maxChecker <= 4
        var maxChecker = Environment.ProcessorCount;
        maxChecker = Math.Max(1, maxChecker);
        maxChecker = Math.Min(4, maxChecker);

        // 4 <= maxDownloader <= 8
        var maxDownloader = Environment.ProcessorCount;
        maxDownloader = Math.Max(4, maxDownloader);
        maxDownloader = Math.Min(8, maxDownloader);

        return new ParallelGameInstaller(maxChecker, maxDownloader, 2048,  httpClient);
    }

    public ParallelGameInstaller(
        int maxChecker,
        int maxDownloader,
        int boundedCapacity,
        HttpClient httpClient) : base(httpClient)
    {
        if (maxChecker <= 0)
            throw new ArgumentException(nameof(maxChecker));
        if (maxDownloader <= 0)
            throw new ArgumentException(nameof(maxDownloader));

        MaxChecker = maxChecker;
        MaxDownloader = maxDownloader;
        BoundedCapacity = boundedCapacity;
    }

    public int MaxChecker { get; }
    public int MaxDownloader { get; }
    public int BoundedCapacity { get; }

    ThreadLocal<ByteProgress>? progressStorage;
    int totalFiles = 0;
    int progressedFiles = 0;

    protected override async ValueTask Install(
        IEnumerable<GameFile> gameFiles,
        CancellationToken cancellationToken)
    {
        progressStorage = new ThreadLocal<ByteProgress>(
            () => new ByteProgress(), true);
        totalFiles = 0;
        progressedFiles = 0;

        using var pipelineCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var (firstBlock, lastBlock) = buildBlock(pipelineCancellation);
        var completion = Task.WhenAll(firstBlock.Completion, lastBlock.Completion);

        // Keep reporting even when enumeration is slow and every send completes synchronously.
        var pipeline = Task.Run(
            () => runPipeline(gameFiles, firstBlock, completion, pipelineCancellation.Token),
            pipelineCancellation.Token);

        try
        {
            const int reportIntervalMs = 500;
            while (!pipeline.IsCompleted)
            {
                aggregateAndReportByteProgress();
                await Task.WhenAny(pipeline, Task.Delay(reportIntervalMs));
            }

            await pipeline;
            aggregateAndReportByteProgress();
        }
        catch
        {
            cancelPipeline(pipelineCancellation);
            try
            {
                await Task.WhenAll(pipeline, completion);
            }
            catch
            {
                // Observe cleanup failures without replacing the original error.
            }

            cancellationToken.ThrowIfCancellationRequested();
            throw;
        }
        finally
        {
            progressStorage.Dispose();
            progressStorage = null;
        }
    }

    private async Task runPipeline(
        IEnumerable<GameFile> gameFiles,
        ITargetBlock<GameFile> firstBlock,
        Task completion,
        CancellationToken cancellationToken)
    {
        var queue = new HashSet<GameFile>(GameFilePathComparer.Default);
        foreach (var gameFile in gameFiles)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            if (string.IsNullOrEmpty(gameFile.Url) || string.IsNullOrEmpty(gameFile.Path))
                continue;

            if (!queue.Add(gameFile))
                continue;

            if (IsExcludedPath(gameFile.Path))
                continue;

            addProgressToStorage(gameFile.Size, 0);
            Interlocked.Increment(ref totalFiles);

            FireFileProgress(totalFiles, progressedFiles, gameFile.Name, InstallerEventType.Queued);
            try
            {
                if (!await firstBlock.SendAsync(gameFile, cancellationToken))
                    break;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Await both blocks below so a worker failure takes precedence over a canceled send.
                break;
            }
        }

        firstBlock.Complete();
        await completion;
    }

    private static void cancelPipeline(CancellationTokenSource cancellation)
    {
        try
        {
            cancellation.Cancel();
        }
        catch (AggregateException)
        {
            // A throwing cancellation callback must not mask the original failure.
        }
    }

    private (ITargetBlock<GameFile>, IDataflowBlock) buildBlock(CancellationTokenSource cancellation)
    {
        Debug.Assert(progressStorage != null);

        var cancellationToken = cancellation.Token;
        var checkBlock = new TransformBlock<GameFile, (GameFile, bool)>(gameFile =>
        {
            try
            {
                return (gameFile, NeedUpdate(gameFile));
            }
            catch
            {
                cancelPipeline(cancellation);
                throw;
            }
        },
        new ExecutionDataflowBlockOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = MaxChecker,
            BoundedCapacity = BoundedCapacity,
            EnsureOrdered = false
        });
        var downloadBlock = new ActionBlock<(GameFile GameFile, bool NeedUpdate)>(async result =>
        {
            try
            {
                var progress = new ByteProgressDelta(initialSize: result.GameFile.Size, delta =>
                    addProgressToStorage(delta.TotalBytes, delta.ProgressedBytes));

                if (result.NeedUpdate)
                {
                    await Download(result.GameFile, progress, cancellationToken);
                    await result.GameFile.ExecuteUpdateTask(cancellationToken);
                }
                else
                {
                    await result.GameFile.ExecuteUpdateTask(cancellationToken);
                    progress.ReportDone();
                }

                Interlocked.Increment(ref progressedFiles);
                FireFileProgress(totalFiles, progressedFiles, result.GameFile.Name, InstallerEventType.Done);
            }
            catch
            {
                cancelPipeline(cancellation);
                throw;
            }
        },
        new ExecutionDataflowBlockOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = MaxDownloader,
            BoundedCapacity = BoundedCapacity,
            EnsureOrdered = false
        });

        var linkOptions = new DataflowLinkOptions { PropagateCompletion = true };
        checkBlock.LinkTo(downloadBlock, linkOptions);

        return (checkBlock, downloadBlock);
    }

    private void addProgressToStorage(long totalBytes, long progressedBytes)
    {
        progressStorage!.Value += new ByteProgress(totalBytes, progressedBytes);
    }

    private void aggregateAndReportByteProgress()
    {
        Debug.Assert(progressStorage != null);

        var aggregated = progressStorage.Values.Aggregate(
            new ByteProgress(), 
            (acc, progress) => acc + progress);
            
        FireByteProgress(aggregated);
    }
}