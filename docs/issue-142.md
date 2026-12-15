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
