# Issue #173 – Non-array loader responses

The Fabric and Quilt guards discarded an empty sequence and continued into
`EnumerateArray`. Both iterators now stop at the guard, preserving the intended
empty result for `GetLoaders(gameVersion)` and null for `GetFirstLoader(gameVersion)`.

On .NET 10, all three new cases (object, null, number) failed before the fix.
Afterward, all seven cases in `LoaderResponseTests` and
`JsonCompatibilityTests.parse_mod_loader_responses` passed using simulated HTTP responses.
