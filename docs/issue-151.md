# Metadata cancellation (#151)

Asset extraction and Java catalog lookup now pass the caller token to HTTP requests
and JSON parsing. The Java resolver exposes a public overload that accepts a cancellation token
and retains the original overload for binary compatibility.
The cache pipe forwards asynchronous reads and writes with cancellation. After a successful
parse, the asset index, version manifest and version metadata loaders explicitly
call CompleteAsync on each cache pipe. This copies any remaining bytes with the
caller token even if a future parser stops early. Once a nonempty read request
returns zero, completion skips the copy. Disposal never drains the source.

Eleven focused MetadataCancellationTests passed on .NET 10 using local handlers.
They cover pending headers, stream opening and body reads for both extractors, unread bytes on close,
writer cleanup when source disposal throws, partial reads, completion after EOF,
and cancellation during completion. The netstandard2.0 build passed.
The full suite and live downloads were not run. Interrupted writes can still leave
partial cache files. Asset cache publication is tracked separately in #149.

On .NET 10 the HTTP content stream opens with the caller token. The .NET
Standard 2.0 extension checks for cancellation before opening the stream.
That API cannot interrupt opening once started. Subsequent reads use the token.

The tests use enum values for each extractor and request stage. The timeout
and test runner token apply outside the cancellation assertion so only the
operation under test can satisfy it.

The remote manifest helper returns null only when opening the stream raises
an HttpRequestException and local fallback is enabled. Both paths share the parser,
and only the download calls CompleteAsync. All three MojangJsonVersionLoaderTests
passed, including remote loading and local fallback.
