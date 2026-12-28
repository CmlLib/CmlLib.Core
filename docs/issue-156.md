# Issue 156 — Legacy Java selection and verification

The extractor now reads the URL and SHA-1 from the requested OS and architecture used by the runtime path resolver. The public URL helper still uses the host. Extraction requires a digest in the manifest. The installer checks existing files before download, so the extraction task also checks the archive before decompression. Download path allocation and cleanup remain separate in #157.

Three focused .NET 10 tests passed on Linux using an in-memory manifest and local files. They covered Windows x86 and x64 paths, URLs and hashes, rejection of mismatched bytes, and a missing digest. The netstandard2.0 build passed. No live runtime was installed.

## Follow-up

The initial check closed the archive before the decoder reopened it, allowing a replacement between operations. Both extractions also shared one ZIP path. The task now hashes and rewinds one open archive stream, passes it to the decoder, and deletes its own temporary ZIP in a finally block. When integrating #210, keep this stream inside the archive cleanup scope so it closes before deletion.

All four focused tests passed, including extraction of a verified local LZMA archive. The netstandard2.0 build passed. Concurrent path replacement was not simulated.
