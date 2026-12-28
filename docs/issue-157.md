# Legacy Java archive lifetime (#157)

Store `jre-<hash>.lzma` in the system temporary directory using the SHA-256 hash of the full target Java directory path. This avoids creating a runtime directory that Java discovery would treat as installed before extraction. The existing installer compares paths, so child and parent plans share one download while separate directories remain independent. This replaces the per-request GUID and removes legacy Java handling from the launcher, installer and game file model.

Hash calculation moved from `IOUtil` to `HashUtil`. `ComputeSHA256Hex` hashes UTF-8 text and returns uppercase hex for the archive name. `ComputeFileSHA1` retains lowercase hex for existing file checks. `IOUtil` still handles file validation.

The extraction task always removes its temporary ZIP after success, cancellation or failure. It deletes the input archive only when its path matches the temporary path passed to the two-argument constructor. If the caller substitutes another input, both files remain untouched. An interrupted download can remain until the next download overwrites it. Concurrent installs into the same runtime directory are unsupported.

The focused tests cover path deduplication, distinct targets, alternate input preservation, cancellation, successful extraction, truncated headers and exclusive reopening for retry. The mock manifest supplies only the URL used by the extractor. Separate hash tests verify that the shared hex conversion preserves both output formats.
