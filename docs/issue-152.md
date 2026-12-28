# Native extraction failures (#152)

The shared ZIP helper now propagates destination errors to native and legacy
Java extraction callers. It overwrites existing files without assuming they
are valid. If opening fails, it leaves the destination alone. If copying or
closing fails, it attempts to delete the incomplete file and rethrows the
original error. Earlier completed entries remain in place.

On Linux, the original code silently accepted a directory at the file path
and left output after a checksum failure. All four NativeLibraryExtractorTests
passed after the fix on .NET 10, including locked and stale file cases.
The netstandard2.0 build passed. Disk exhaustion was not simulated.
