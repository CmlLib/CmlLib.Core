# Issue 172 — Parallel installer byte progress

A bounded queue could delay every byte report until all files were sent.
Share a 500 ms delay across sends and report inline when it expires, including
while a send is blocked. The total can grow as more files are queued.
No reporting task outlives the install. Keep the final aggregate and return
zero for empty or unknown (nonpositive) totals.

Run `dotnet test --project test --filter-class CmlLib.Core.Test.ParallelInstallerProgressTests`.
Four of five cases failed on 6132e94, including the capacity-one timeout and
empty batch NaN. All five passed after the fix. The bounded test holds the
second download until completed bytes arrive before all six files are queued.
Worker failure cleanup remains separate in PR #133.

The initial delay, subsequent sends and queue drain each used a literal
500 ms delay. All three now use one local constant to keep their timing
consistent when the interval changes.
