# Issue 179 — Console launch logs

Each run owns a synchronized writer. After natural exit or a timeout kill,
the run awaits ProcessWrapper's existing wait task, which calls the parameterless
Process.WaitForExit and drains both readers. Disposal precedes the move to the
success or crash path. The test project links the internal sample source so it
can exercise the run without installing Minecraft or changing the library API.

The console build passed on Linux with .NET 10. The filtered LauncherTestRunTests
test passed with a shell child writing to both pipes after timeout, followed by
a separate early exit. It skips systems without /bin/sh. No game or full suite
was run.

The follow-up grouped the RunAsync parameters and arguments by process,
identity, timing and destination for readability. The linked source now has
its own item group to avoid overlapping PR #227's project reference edits.
The console build and focused regression passed again on Linux.
