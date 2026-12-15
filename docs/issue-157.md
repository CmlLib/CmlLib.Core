# Legacy Java archive lifetime (#157)

Each install plan gets a unique download path. Extraction removes that download and its own temporary ZIP on success, failure or cancellation. Caller-provided archives remain available for retry. Downloads interrupted before the extraction task starts are outside this cleanup scope.

The decoder rejects incomplete properties or length fields before opening the output and disposes both streams deterministically. When combining this change with #156, run digest verification inside the outer cleanup scope before decompression.

On Linux, all three LegacyJavaExtractionTests cases passed on .NET 10 using a local fixture. They cover both truncated header fields, exclusive reopening, retry, independent downloads, cancellation and successful extraction. The netstandard2.0 build also passed. Windows file locking was not tested.
