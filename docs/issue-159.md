# Issue #159 — Windows paths in command-line arguments

`MArgument.FromCommandLine` discarded every backslash as an escape prefix.
The initial fix preserved ordinary separators, but a pair before a closing
quote made the quote literal and absorbed the following arguments.

Count consecutive backslashes in the per-parse argument builder. Before a
double quote, emit one separator per pair. An odd remainder makes the quote
literal. An even count lets the quote open or close a quoted segment.
Preserve the full run elsewhere, including UNC prefixes and trailing separators.

On Linux with .NET 10, four of five initial cases failed before the first fix.
The follow-up reproduced failures with two and three backslashes before a
quote. The ordinary run stayed intact. All 34 tests passed after correction
with `dotnet test --project test --no-restore --filter-namespace CmlLib.Core.Test.CommandParser`.
The checks inspect parsed values without launching a Windows process.
