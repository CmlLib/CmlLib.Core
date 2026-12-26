# Issue 179 — Console launch logs

Each run owns a synchronized writer. After natural exit or a timeout kill,
the run awaits ProcessWrapper's existing wait task, which calls the parameterless
Process.WaitForExit and drains both readers. Disposal precedes the move to the
success or crash path.

The console sample built on Linux with .NET 10. A local check confirmed that
delayed output from both pipes after a timeout stayed in the first log when
the next process exited early. No game was launched. The sample stays outside
the library test project.
