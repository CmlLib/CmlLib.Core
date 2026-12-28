# Issue #147 — Exclusive installation

A separate volatile read and write allowed two callers to enter. Acquire the
per-instance guard with Interlocked.CompareExchange before changing progress
handlers. Release it in finally so a throwing exclusion iterator also allows retry.

After review, the retry test releases the installer before the first call so
skipping exclusion enumeration fails the assertion without hanging. The
concurrency test starts both callers from one signal and keeps the accepted
install open until both have attempted entry. It checks that one call fails
and only the successful caller receives progress. Scheduling can still mask
the original race.

Both GameInstallerBaseTests passed on .NET 10.
