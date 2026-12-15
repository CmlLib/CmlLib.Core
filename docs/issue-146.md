# Issue #146 — BasicGameInstaller exclusions

Check the destination path against `ExcludeFiles` before inserting the file into the queue.
Previously, the exclusion skipped progress accounting but left the file queued for download and update.

On Linux with .NET 10, the focused test recorded both URLs before the fix.
After the fix, only the included file was requested and updated. The excluded file remained absent.

```sh
dotnet test --project test/CmlLib.Core.Test.csproj --filter-class CmlLib.Core.Test.Installers.BasicGameInstallerTests
```
