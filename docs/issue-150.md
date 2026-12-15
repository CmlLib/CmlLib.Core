# Repeatable file sequences (#150)

Java and asset file iterators shared a JSON document that the first pass
could dispose. Both async methods now collect files into arrays while they
own the document or index. This uses memory for the complete result and
surfaces extraction errors during the async call. Asset index selection and
the public extractor helper's disposal option remain unchanged.

On Linux with .NET 10, both new tests reproduced ObjectDisposedException on
6132e94. After the fix, both FileSequenceTests and all three existing
AssetFileExtractorTests passed using local data. The full suite was not run.
