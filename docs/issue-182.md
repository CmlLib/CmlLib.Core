# Inherited profile installation (#182)

Run the built-in Java and client extractors once for the selected profile.
Other extractors still visit every parent. Java uses the same inherited
declaration as launch. A local JAR name takes precedence, then a local
client, then the parent JAR. Forge's ignore list follows that filename
while other version placeholders retain the selected profile ID.

## Verification

Run `dotnet test --project test --filter-class CmlLib.Core.Test.FileExtractors.InheritedProfileTests`.
Six cases passed on .NET 10 on Linux. Offline Windows x64 fixtures compare
the installer queue and process arguments for inherited files, a custom JAR
name and local Java/client metadata with no legacy runtime available.
A mutable profile also retains an explicit main JAR ID. No game was launched.

## Review corrections

A mutable profile can point to itself. The previous recursive lookup could
overflow the stack before any other traversal guard ran. The JAR lookup now
walks built-in profiles iteratively and throws `VersionDependencyException`
on a repeated object. It honors mutable parent overrides and delegates to
custom profiles through their own `MainJarId`. Tests cover self-reference,
distinct objects sharing an ID, a custom supplier and a mutable parent
override. The .NET Standard 2.0 build also passed without warnings.

Both extraction callers currently pass the launcher rules context. Keeping
the private context parameter lets PR #209 supply per-launch features while
the parent flag independently controls Java and client extraction.
