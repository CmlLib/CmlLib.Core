# Issue 172 — Parallel installer byte progress

A bounded queue could delay every byte report until all files were sent.
The initial fix checked a shared timer inside each send. To simplify the
send loop, `runPipeline` now handles enqueueing and waits for downloads.
One loop reports progress while that task runs, waits up to 500 ms between
reports and emits a final aggregate on success. The total can grow as files
are queued. Empty or unknown (nonpositive) totals yield a ratio of zero.

If a progress callback throws, cancel and await the producer and both
blocks before releasing progress storage. Preserve the original error.

## Integration with PR #133

Adapted the failure handling and six tests from PR #133 (10699ff) to the
single reporting loop. Observe both blocks from the start so a download
failure cancels blocked sends. Stop enqueueing when the checker declines
a file. Internal cancellation preserves the worker error. If the caller
already cancelled, a later read failure must not override that cancellation.
Cleanup waits for in-flight workers, including those that ignore cancellation.

## Verification

Four of the five original progress cases failed on 6132e94. Before integration,
the bounded download failure case timed out on 01cd5a3. During integration,
a late I/O failure sometimes replaced caller cancellation. After fixing that
race, all 12 tests passed on SDK 10.0.116 and the cancellation case passed
five additional runs. The two callback tests cover cooperative cancellation
and workers that continue until released.

```sh
dotnet test --project test --filter-class CmlLib.Core.Test.ParallelInstallerProgressTests --filter-class CmlLib.Core.Test.Installers.ParallelGameInstallerTests
```

## Review follow-up

Both suites now use the existing `SyncProgress<ByteProgress>` for inline
callbacks. Enumeration and progress failures share the same checks for
worker completion and original exception identity. All 12 focused tests passed.

Even before this change, an HTTP Content-Length larger than the expected
file size could increase the denominator on the first read. Reporting during
enqueueing adds another reason for the ratio to fall as files are discovered.

## Cancel on individual worker failure

Waiting for download block completion delayed cancellation until every
in-flight download finished. A sibling waiting for cancellation could
therefore block the entire pipeline. Both delegates now cancel the linked
token on failure and rethrow. If a send is canceled, the producer awaits
both blocks so that the worker error can surface. A throwing cancellation
callback cannot bypass cleanup or replace the initiating error.

Caller cancellation takes priority at the end of cleanup. For concurrent
failures, accept the exception selected by Dataflow and Task.WhenAll.
There is no separate first-error store. Workers that ignore cancellation
can still delay the return from Install.

Before this change a sibling waited for the external timeout and a throwing
cancellation callback replaced a progress failure with AggregateException.
The focused tests also check exception identity when a progress callback
throws its own OperationCanceledException.
All 15 focused tests passed on .NET 10. The netstandard2.0 build passed without warnings.

## Progress during lazy enumeration

Run the producer on the thread pool so the reporting loop can start even
when every send completes synchronously. Extractor calls stay in the launcher.
Deferred iterator bodies and inline Queued callbacks now run on the thread
pool and must not assume UI thread access. The first report can precede the
first file. A synchronous iterator that blocks still needs to return before
cleanup can finish.

The regression iterator waits for the first completed byte before finishing
enumeration. It timed out on 3ee2d8e. All 16 focused tests passed after the
change, and the netstandard2.0 build passed without warnings.

## Cancellation before filtering

Check cancellation before filtering each yielded file. Break out of the loop
so both blocks still complete and a worker failure can reach the caller.
On 465e38e the regression iterator advanced past a duplicate after cancellation.
It now stops at that item and reports only the first file as queued.

The tests share the synchronous download-start wait and download failure
assertions. All 17 focused tests passed and netstandard2.0 built without
warnings. The existing Dataflow behavior for cancellation exceptions raised
by Done callbacks remains unchanged.
