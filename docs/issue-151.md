# Metadata cancellation (#151)

Asset extraction and Java catalog lookup now pass the caller token to HTTP requests
and JSON parsing. The Java resolver exposes a public overload that accepts a cancellation token
and retains the original overload for binary compatibility.
The three cache writers use writeToEndOnClose. This supersedes the original
request to avoid draining after failure. Once a read succeeds, the cache write
finishes without cancellation. Closing the pipe synchronously copies unread
bytes even after cancellation or a parse error, then closes both streams.
This may delay cancellation or mask the original error if copying fails.
Network or disk errors can still leave partial files.

Java catalog and file manifest requests share one JSON download helper.
The tests share a cancellation signal and cover both close policies in one
theory. Canceling version manifest deserialization after the first byte verifies
source disposal, exclusive cache access and complete contents.

All 16 focused .NET 10 cases passed (12 metadata cancellation and pipe cases,
three manifest loader cases and one Java manifest compatibility case).
The netstandard2.0 build passed. No full suite or live downloads ran.

On .NET 10 the HTTP content stream opens with the caller token. The .NET
Standard 2.0 extension checks for cancellation before opening the stream.
That API cannot interrupt opening once started. Subsequent reads use the token.

The tests use enum values for each extractor and request stage. The timeout
and test runner token apply outside the cancellation assertion so only the
operation under test can satisfy it.

The remote manifest helper returns null only when opening the stream raises
an HttpRequestException and local fallback is enabled. Both paths share the parser.
