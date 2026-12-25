# Issue 172 — Parallel installer byte progress

A bounded queue could delay every byte report until all files were sent.
The initial fix checked a shared timer inside each send. To simplify the
send loop, `runPipeline` now handles enqueueing and waits for downloads.
One loop reports progress while that task runs, waits up to 500 ms between
reports and emits a final aggregate on success. The total can grow as files
are queued. Empty or unknown (nonpositive) totals yield a ratio of zero.

If a progress callback throws, cancel and await the producer and both
blocks before releasing progress storage. Preserve the original error.
PR #133 also covers cleanup and handles a downstream failure that leaves
the producer blocked on a full queue. That case remains separate.

Run `dotnet test --project test --filter-class CmlLib.Core.Test.ParallelInstallerProgressTests`.
Four of the original five cases failed on 6132e94, including the capacity-one
timeout and empty batch NaN. All six passed after the refactor on SDK 10.0.116.
The additional case checks that a blocked download stops before the caller
receives the original progress callback exception.
