# Issue 155 — Launcher extractor configuration

Replacing the Java resolver or rules evaluator after `CreateDefault` left the
original dependencies in the default extractors. At launcher construction,
rebuild only affected factory-created extractors. Copy the edited collection
to preserve ordering, removals, custom entries and server settings without
changing earlier launchers. Explicit collections and native extractors retain
their identity. Java runtime selection is unchanged.

On Linux with .NET 10, the original code used the old Java root and skipped
the replacement evaluator for both library and native extraction. All four
`LauncherParametersTests` passed after the fix using local manifest responses.
Verification covered file destinations and launcher configuration only.

The initial fix tracked six factory references independently. The follow-up
groups them in one private record using the original `DefaultFileExtractors`
for identity checks. Separate guards preserve explicit overrides before
checking which dependencies changed. This simplifies the decision without
changing the public API or the intended behavior.
