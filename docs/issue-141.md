# Issue #141 — Preserve valid libraries

The collection-wide catch discarded previously parsed libraries and stopped
iteration. With SkipError enabled, JsonVersion now skips individual entries
that throw any exception, preserving the original exception coverage.
Missing libraries still
yield an empty collection. Strict mode still rejects a non-array or a malformed entry.

On Linux with .NET 10, JsonVersionLibraryTests reproduced the empty result
before the fix. Both focused tests passed afterward. They check ordering around
invalid clientreq and natives values and the strict exception for clientreq.
The full suite was not run.
