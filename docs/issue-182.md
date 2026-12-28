# Java inheritance (#182)

The requested scope was narrowed to Java. Extraction now uses the nearest
Java declaration, matching launch. The installer still visits each profile
and deduplicates files by path. Different runtime paths remain distinct.
MainJarId and client handling retain their original behavior, so duplicate
client JARs are still possible.

Two offline InheritedProfileTests passed on .NET 10 with Windows x64 rules.
They offer only the expected runtime to check inheritance and an explicit
child runtime. No live installation was run.

## Why the client JAR keeps the profile name

The Forge installer profiles for 1.17.1-37.0.48, 1.18.2-40.2.0,
1.19.2-43.2.0 and 1.20.1-47.2.0 include `${version_name}.jar` in
`-DignoreList`. Changing only `MainJarId` to the parent ID breaks that match.

With Forge 47.2.0's JVM options and BootstrapLauncher 1.1.2 on Java 27,
`-Dbsl.debug` showed that the loader skipped `1.20.1-forge-47.2.0.jar`.
The same vanilla client exposed as `1.20.1.jar` became module `_1._20._1`
containing `net.minecraft.server`. That package can conflict with the
Minecraft module, as illustrated by [MojoLauncher #632](https://github.com/MojoLauncher/MojoLauncher/issues/632).
This isolated probe omitted the launch service, so both runs stopped after
module discovery. It verified filename handling only.

Keep the profile-specific path even when this stores identical bytes twice.
Any future deduplication should preserve the filename seen by Forge or
verify loader-specific exclusions before changing it.
