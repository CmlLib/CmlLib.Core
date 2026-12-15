# Issue #138 — Reuse verified Mojang profiles

Installation and process building call GetAndSaveVersionAsync on the same collection.
The remote entry previously fetched the profile both times. Check the requested
root and version on each call and parse the same stream whose SHA-1 matches the
manifest. Leave IsSaved unchanged because the caller can switch roots.

ProfileReuseTests reproduced HTTP 503 on the second lookup before the fix.
All four cases passed on .NET 10 Linux after the fix. A matching file required
one request total. Modified content, a different root, and absent SHA-1 required
a second request. The tests use a fake endpoint and exercise the collection
without installing or launching Minecraft.

The initial implementation checked the concrete provider type in the base
constructor. To remove that dependency, only MojangVersionMetadata sets the
private protected init property for the manifest digest. Other providers
remain opted out. All four ProfileReuseTests passed again after this change.
