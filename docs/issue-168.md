# Issue #168 — Missing release dates

The sorter compared DateTimeOffset.MinValue as the earliest date for both settings.
For AsLatest, reverse the comparison when either date is missing before applying
the sort direction. Two missing dates still tie, and AsOldest keeps the default order.

On Linux with .NET 10, VersionMetadataSorterTests covered both settings in both
directions using two releases of the same type. Both AsLatest cases failed before
the fix. All four passed afterward. Only this test class ran.
