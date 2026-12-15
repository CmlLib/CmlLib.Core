# Issue #159 — Windows paths in command-line arguments

`MArgument.FromCommandLine` discarded every backslash as an escape prefix.
Keep the existing escape for a literal double quote. Otherwise append the
backslash and process the next character in the original quoting context.
This preserves UNC prefixes and trailing separators while allowing unquoted
whitespace to separate arguments.

On Linux with .NET 10, four of the five new cases failed before the change.
All 31 tests passed after the change with
`dotnet test --project test --filter-namespace CmlLib.Core.Test.CommandParser`.
The checks inspect parsed values without launching a Windows process.
