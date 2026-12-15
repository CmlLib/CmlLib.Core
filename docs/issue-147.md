# Issue #147 — Exclusive installation

A separate volatile read and write allowed two callers to enter. Acquire the
per-instance guard with Interlocked.CompareExchange before changing progress
handlers. Release it in finally so a throwing exclusion iterator also allows retry.

Both GameInstallerBaseTests passed on .NET 10. They cover retry after partial
enumeration and overlapping calls with distinct progress handlers. The overlap
test pauses one install and checks rejection without relying on thread timing.
