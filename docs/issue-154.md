# Issue #154 — Java runtime selection

Only profiles without a Java declaration default to `jre-legacy`. If the selected
component has no manifest URL for the target platform, extraction throws
`InvalidOperationException` before requesting runtime files. This prevents Java 8
files from being installed in a Java 21 directory.

On .NET 10 under Linux, the original extractor silently accepted missing delta
and empty component declarations. All three JavaFileExtractorTests passed after
the fix, including the legacy path check. The tests simulate Windows x86 with
an in-memory catalog and do not install or launch Java.
