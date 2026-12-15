# Issue #171 · Automatic downloader count

Keep the documented range of four to eight downloaders. After applying the
minimum of four, `CreateAsCoreCount` now caps the count at eight with `Math.Min`.
Explicit constructor settings remain unchanged.

Before the fix, the factory test reported 16 downloaders with
`DOTNET_PROCESSOR_COUNT=16`. After the fix, the focused .NET 10 test passed
in separate processes reporting 2, 4, 6, 8 and 16 processors, with expected
downloader counts of 4, 4, 6, 8 and 8 respectively.

The factory test was removed after verification as requested.
