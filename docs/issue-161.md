# Legacy game arguments (#161)

Use the shared command-line parser before interpolation to keep quoted values
together and ignore repeated separators. Each token still gets its own
`MArgument`. Modern arrays and inheritance are unchanged.

The review identified a path regression on dev at 6132e94. The new legacy
profile test reproduced it through `GetGameArguments(false)`, returning
`C:GamesWorld` for `C:\Games\World` before a quoted title and a flag.

## Windows paths (#159)

PR #193 supersedes #183. Both `CommandLineStates.cs` and
`CommandLinePathTests.cs` match #183 at
`d368d90574a22cd43159ffad4a00aa19551358f5`. The parser preserves ordinary
backslashes and UNC prefixes. Before a double quote, each pair produces
one backslash and an odd remainder makes the quote literal.

## Command-line round trips

The follow-up checks exposed three serialization failures. Double backslashes
before a closing quote and emit one additional backslash before a literal
quote. Preserve ordinary path separators. Escape positional values when
adding them to the command line so the public keyless `ToString()` keeps
its existing raw-value behavior.

Seven of eight new round-trip cases failed before the fix. All 34 tests in
the command parser namespace passed afterward on Linux with .NET 10.
The tests parse the built string and verify the following flag stays separate.

After importing all eight path cases from #183, all 42 command parser tests
and eight tests in `LegacyGameArgumentsTests` and `JsonArgumentParserTests`
passed on Linux with .NET 10. No Windows process was launched.

## Process argument boundaries (#160)

PR #193 supersedes #189. The existing serializer already applies the same
backslash rules, so only `ProcessArgumentTests.cs` was imported from
`18bb1fab68abc11fd235fd4fd1a27432d2e7c4b4`. All 47 command parser tests
passed on Linux with .NET 10. The five imported cases verified both the
command text and the arguments received by `/usr/bin/printf`, including
the flag and value after each path or literal quote.
