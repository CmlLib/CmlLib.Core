# Issue #181 — Isolate tracked values per invocation

Each benchmark call owns its tracked locals and disposes them after joining the
workers. This keeps aggregation concurrent with updates. Construction and disposal
remain timed so direct calls also work without BenchmarkDotNet lifecycle hooks.

The test project references only the library. Run the standalone .NET 10 check
from the repository root with `dotnet run --no-cache --file docs/issue-181.cs`.
The flag forces a rebuild after changes to the referenced benchmark project.

Each method runs with two workers and then zero on the same instance. The first
call joins both workers, so the second call exposes any retained totals without
depending on scheduling. Both methods returned 20,000,000 on the second call
before the fix and zero afterward. This check does not measure performance.
