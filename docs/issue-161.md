# Legacy game arguments (#161)

Use the shared command-line parser before interpolation to keep quoted values
together and ignore repeated separators. Each token still gets its own
`MArgument`. Modern arrays and inheritance are unchanged.

The review identified a path regression on dev at 6132e94. The new legacy
profile test reproduced it through `GetGameArguments(false)`, returning
`C:GamesWorld` for `C:\Games\World` before a quoted title and a flag.

To preserve paths independently of merge order, #193 includes the exact
`src/CommandParser/CommandLineStates.cs` from #183 at
`d368d90574a22cd43159ffad4a00aa19551358f5`. Merge #183 first so its
dedicated parser tests land with the shared fix.

After the correction, all eight tests in `LegacyGameArgumentsTests` and
`JsonArgumentParserTests` and all 26 command parser tests on this branch
passed on Linux with .NET 10. No Windows process was launched.

## Command-line round trips

The follow-up checks exposed three serialization failures. Double backslashes
before a closing quote and emit one additional backslash before a literal
quote. Preserve ordinary path separators. Escape positional values when
adding them to the command line so the public keyless `ToString()` keeps
its existing raw-value behavior.

Seven of eight new round-trip cases failed before the fix. All 34 tests in
the command parser namespace passed afterward on Linux with .NET 10.
The tests parse the built string and verify the following flag stays separate.
