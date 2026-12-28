# Legacy Java archive lifetime (#157)

Keep the download at `jre.lzma` in each target Java directory. The existing installer compares paths, so child and parent plans share one download while separate directories remain independent. This replaces the per-request GUID and removes legacy Java handling from the launcher, installer and game file model.

The extraction task deletes its own download and temporary ZIP after success, cancellation or failure. Cleanup is opt-in through the task’s TemporaryArchivePath property and applies only when the input path matches. Caller-supplied archives remain available for retry by default. An interrupted download can remain until the next download overwrites it. Concurrent installs into the same runtime directory are unsupported.

The focused tests cover path deduplication, distinct targets, cancellation, successful extraction, truncated headers and exclusive reopening for retry.
