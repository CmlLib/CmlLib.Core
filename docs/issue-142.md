# Issue 142 — Legacy game argument inheritance

A child without a replacement lost its parent's legacy arguments because every
ancestor supplied only its base argument list. Select the nearest JSON profile
with a nonempty legacy template and no modern game list. Use its full arguments
once, preserving parent-first ordering and each profile's modern game additions.
Tokenization stays unchanged.

On Linux with .NET 10, two of three cases failed before the fix. All three
passed afterward, covering inheritance, explicit replacement and modern additions
over a multi-level legacy chain. Only the focused tests ran.

```sh
dotnet test --project test --filter-class CmlLib.Core.Test.Version.InheritedLegacyArgumentsTests
```

## Review follow-up

Selection and parsing checked for a missing `arguments.game` separately.
Selection now uses the cached parser result so both paths use the same lookup.
A missing key permits legacy fallback. A malformed container or game list
still follows `SkipError` and cannot activate that profile's legacy template.
All seven focused cases passed, including missing keys, malformed values and
strict error handling.
