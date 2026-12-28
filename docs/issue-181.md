# Issue #181 — Isolate tracked values per invocation

Each benchmark call owns its tracked locals and disposes them after joining the
workers. This keeps aggregation concurrent with updates. Construction and disposal
remain timed so direct calls also work without BenchmarkDotNet lifecycle hooks.

A local .NET 10 check ran each method with two workers and then zero on the
same instance. Before the fix the second call returned 20,000,000 for both
methods. After the fix both returned zero. No timings were measured.
