# Inherited profile installation (#182)

Run the built-in Java and client extractors once for the selected profile.
Other extractors still visit every parent. Java uses the same inherited
declaration as launch. A local JAR name takes precedence, then a local
client, then the parent JAR. Forge's ignore list follows that filename
while other version placeholders retain the selected profile ID.

## Verification

Run `dotnet test --project test --filter-class CmlLib.Core.Test.FileExtractors.InheritedProfileTests`.
Four cases passed on .NET 10 on Linux. Offline Windows x64 fixtures compare
the installer queue and process arguments for inherited files, a custom JAR
name and local Java/client metadata with no legacy runtime available.
A mutable profile also retains an explicit main JAR ID. No game was launched.
