# Issue #180 — Benchmark file ownership

The supplied directory may already contain numbered files. Each setup and cleanup
cycle uses a unique child directory for generation, extraction, and deletion.
The test project links the helper source to avoid a dependency on BenchmarkDotNet.

The focused test failed before the fix because extraction included the marker.
After the fix, two runs shared an isolated parent safely. Cleaning one left the
other intact, and both the marker and the original `0.dat` retained their contents.

`dotnet test --project test --filter-class CmlLib.Core.Test.RandomFileExtractorTests` passed (1 test).
