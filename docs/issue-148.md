# Issue #148 — Equal-length file copies

FileCopyTask now checks an equal-length destination against the expected SHA-1, computing it from the source when no hash is supplied. Missing or differently sized destinations still copy immediately.

On Linux with .NET 10, both stale destination cases in FileCopyTaskTests retained OLD before the fix. All three cases passed afterward, including the timestamp check for an unchanged destination. Only this test class ran.

The follow-up tests showed that an empty hash and an uppercase SHA-1 both caused identical files to be rewritten. The private DestinationMatches method now checks existence and length before hashing, falls back to the source for null or empty hashes, and compares digests using ordinal case-insensitive equality. This keeps the change local to FileCopyTask. All five FileCopyTaskTests passed on Linux with .NET 10 after the correction.
