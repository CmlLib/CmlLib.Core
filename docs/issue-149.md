# Asset index selection (#149)

For profiles with only an asset ID, read the local index without a digest.
Skip missing files, invalid JSON, and indexes whose root or objects property
is not a JSON object.

The revised scope removes staged downloads and post-download SHA-1 checks.
Profiles with a URL or digest retain the original cache comparison and
PipedStream download path. A mismatched response can still replace the cache.

All six AssetIndexSelectionTests passed on .NET 10 with local files and stubbed
HTTP. The netstandard2.0 build passed. No full suite or live downloads ran.
