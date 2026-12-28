# Issue #180 — Benchmark file ownership

The supplied directory may already contain numbered files. Each setup and cleanup
cycle uses a unique child directory for generation, extraction, and deletion.

A local check ran two instances under the same parent. Before the fix,
extraction included an unrelated marker file. After the fix, cleaning up
one instance left the other intact. The marker and a pre-existing `0.dat`
kept their original contents. The benchmark stays outside the library test project.
