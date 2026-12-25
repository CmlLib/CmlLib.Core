# Preserving installed loader profiles (#167)

Fabric and Quilt pass the response stream to IOUtil.WriteAtomicallyAsync.
It copies the bytes to a unique sibling file, closes it, then replaces the
destination or moves the file into place on first install. A failed copy
leaves the original intact. Cleanup is best effort so an I/O or permission
error deleting the temporary file cannot mask the original failure.
IOUtil.MoveOverwrite uses the same implementation on both targets. It tries
File.Move first and falls back to File.Replace
On netstandard2.0 it tries File.Move first and falls back to File.Replace
when the move fails with an IOException and the destination exists. This
handles another writer creating the destination during first install.

The initial implementation parsed the staged JSON and checked its root type.
The revised scope limits the helper to atomic writes. If the stream ends
normally, even malformed JSON replaces the old file. The version loader
parses the profile when requested. Reinstalling can replace a damaged file.

When integrating #212, serialize the profile with its local alias and pass
the resulting stream to IOUtil.WriteAtomicallyAsync.

Both LoaderProfileWriteTests cases passed on Linux with .NET 10 using local
HTTP fixtures. They check first install, byte preservation after an IOException,
cleanup, and successful replacement. The netstandard2.0 build passed.
Before unifying the implementations, a Linux probe loaded both assemblies
on .NET 10. Both passed
25 rounds of four concurrent first writes and preserved the original exception
and installed bytes when directory permissions prevented cleanup. Windows
and older runtimes were not exercised.
