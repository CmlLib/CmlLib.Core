# Issue 137 — Verify downloaded version profiles

Mojang metadata now retains the manifest SHA-1. When present, the download
is buffered in memory so the exact bytes can be checked before parsing or
opening the destination. A mismatch raises `InvalidDataException`. Profiles
without a digest keep the existing streaming behavior.

On Linux with .NET 10, both mismatch cases failed before the fix. All four
`MojangProfileHashTests` cases passed afterward using simulated HTTP responses.
They cover all three retrieval and save methods on mismatch, absent and existing
files, and successful saves with a matching or missing digest. The library
also built for netstandard2.0. The full suite was left to CI.
