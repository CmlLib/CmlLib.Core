# Asset index selection (#149)

ID-only profiles can use a parseable local index. Missing or malformed JSON
leaves the asset list empty. Profiles with a URL and no digest still refresh
from the server.

Stage downloads beside the destination so a failed SHA-1 check or JSON parse
cannot overwrite the cache. A digest mismatch raises `InvalidDataException`
before the extractor returns any asset files.

The follow-up moved cache selection into `canUseLocalIndex` to make the
URL-only refresh rule explicit. Before the fix, enumerating an ID-only cache
with `[]` or `{"objects":[]}` threw `InvalidOperationException`. The extractor
now requires an object root and an object-valued `objects` property for
ID-only caches, skipping invalid shapes before enumeration.

Seven focused tests in `AssetIndexSelectionTests` passed on .NET 10 using local
files and a stub HTTP handler. They cover valid and malformed local JSON,
mismatches with and without a prior cache, and a matching replacement.
The netstandard2.0 build also passed. No live downloads or full suite were run.
