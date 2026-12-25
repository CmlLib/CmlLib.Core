# Preserving installed loader profiles (#167)

Fabric and Quilt pass the response stream to IOUtil.WriteAtomicallyAsync.
It copies the bytes to a unique sibling file, closes it, then replaces the
destination or moves the file into place on first install. A failed copy
leaves the original intact and the helper removes the temporary file.

The initial implementation parsed the staged JSON and checked its root type.
The revised scope limits the helper to atomic writes. If the stream ends
normally, even malformed JSON replaces the old file. The version loader
parses the profile when requested. Reinstalling can replace a damaged file.

When integrating #212, serialize the profile with its local alias and pass
the resulting stream to IOUtil.WriteAtomicallyAsync.

Both LoaderProfileWriteTests cases passed on Linux with .NET 10 using local
HTTP fixtures. They check first install, byte preservation after an IOException,
cleanup, and successful replacement. The netstandard2.0 build passed.
Windows file replacement was not exercised.
