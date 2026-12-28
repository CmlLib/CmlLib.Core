# Issue #174 — Changelog fallback

A version key can exist even when the feed omits its body or supplies JSON null.
Check the body at lookup time so both cases reach the configured alternate URL.
This preserves the available version list and keeps non-null feed bodies authoritative.

Run `dotnet test --project test --filter-class CmlLib.Core.Test.ChangelogsTests`.
The missing and null body cases failed before the fix. All four cases passed
afterward, including an empty feed and a populated body. The HTTP handler
records alternate requests without contacting live services.
