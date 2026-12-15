# Issue #143 — Preserve single-object argument rules

Pass both object and array `rules` to `JsonRulesParser`. Use `compatibilityRules`
only when `rules` is absent or has an unsupported shape.

Before the fix, the regression test built `-Xmx1G` instead of `--demo`.
After the fix, all seven tests matching `FullyQualifiedName~JsonArgument`
passed on .NET 10 / Linux. The command assertion covers both rule shapes,
precedence over conflicting compatibility rules, and fallback when rules are absent.
