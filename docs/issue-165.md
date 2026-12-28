# Quilt profile host (#165)

Use the same configured host for profile downloads and loader discovery.
The default constructor still selects `https://meta.quiltmc.org`.

A recording HTTP handler verified both request URLs without contacting Quilt.
Before the fix, only the profile request used the default host. After the fix,
both requests used `https://example.org`. The focused test passed on .NET 10.

```sh
dotnet test --project test/CmlLib.Core.Test.csproj --filter-class CmlLib.Core.Test.QuiltInstallerTests
```
