# Legacy Java archive lifetime (#157)

Each install plan gets a unique download path. Extraction removes that download and its own temporary ZIP on success, failure or cancellation. Caller-provided archives remain available for retry. The built-in installers create the generated path exclusively and remove it if the download fails or is cancelled before extraction. A replacement path supplied by a caller does not inherit this cleanup behavior.

The launcher runs the optional legacy extractor only for the requested version because it resolves the same runtime for every ancestor. Before this correction, a child and parent queued two paths and a simulated HTTP 503 left an empty archive. The regression test now checks that each attempt queues one archive, removes it after the failure and uses a fresh path on retry.

The decoder rejects incomplete properties or length fields before opening the output and disposes the output. The task owns the input stream and closes it before deleting the download. When combining this change with #156, verify and rewind that same stream inside the outer cleanup scope before decompression.

On Linux, all four LegacyJavaExtractionTests cases passed on .NET 10 using a local fixture. They cover both truncated header fields, exclusive reopening, retry, independent downloads, cancellation and successful extraction. The netstandard2.0 build also passed. Windows file locking was not tested.
