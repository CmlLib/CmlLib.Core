# Issue 139 — Cyclic parent versions

Mutable versions can bypass metadata validation. Each enumeration of
`EnumerateToParent` tracks object references and throws
`VersionDependencyException` before yielding a repeated instance. This keeps
lookups lazy and allows distinct versions with equal values or IDs. The private
comparer supports .NET Standard 2.0.

All three `ParentVersionTests` passed on .NET 10, covering self-reference,
a missing property in a two-object cycle, and distinct equal versions.
The .NET Standard 2.0 library build passed. The full suite was left to CI.
