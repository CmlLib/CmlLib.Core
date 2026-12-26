# Issue 160 — Preserve process argument boundaries

Keep the string returned by `CommandLineBuilder.Build()` compatible with
`ProcessStartInfo.Arguments`. Double backslashes before a closing quote
so the quote ends the argument. Before a literal quote, also add one
backslash to escape the quote. Other runs stay unchanged.

On Linux with .NET 10, four of five new cases failed before the fix.
Afterward all 10 tests in ProcessArgumentTests and CommandLineBuilderTests
passed. The tests checked the built string and used `/usr/bin/printf` to
confirm the path, `--uuid` and `abc` arrived separately. Hosts without
that executable check only the string. Windows was not tested locally.
