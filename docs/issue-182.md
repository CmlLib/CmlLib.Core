# Java inheritance (#182)

The requested scope was narrowed to Java. Extraction now uses the nearest
Java declaration, matching launch. The installer still visits each profile
and deduplicates files by path. Different runtime paths remain distinct.
MainJarId and client handling retain their original behavior, so duplicate
client JARs are still possible.

Two offline InheritedProfileTests passed on .NET 10 with Windows x64 rules.
They check inherited paths using the installers' comparer and an explicit
child runtime. No live installation was run.
