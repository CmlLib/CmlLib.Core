# Issue #153 — Windows ARM64 Twitch natives

Minecraft 1.7.10 and 1.8.9 use Twitch native mappings that expand to an
unavailable Windows ARM64 classifier. The OS rule alone cannot establish
whether an x64 JVM will run. When the classifier table has no matching
entry, native path resolution now reports the library and requested
classifier via `NotSupportedException`. Metadata without a classifier
table still uses generated paths.

The Twitch regression failed before the fix. All 10 tests in
`NativeClassifierTests` and `LibraryFileExtractorTests` passed afterward
on Linux x64 with .NET 10 and simulated target rules. No live downloads
or Windows launches were tested.
