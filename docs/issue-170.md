# Issue #170 – Preserve extractor order on indexed removal

Removing by value deleted the first matching extractor. Delegate to the backing
list's `RemoveAt(index)` so removing index 2 from [A, B, A] leaves [A, B].

The focused test failed before the fix with B first and passed after the fix.
It checks both remaining instances and their order.

```sh
dotnet test --project test/CmlLib.Core.Test.csproj --filter-class CmlLib.Core.Test.FileExtractors.FileExtractorCollectionTests
```
