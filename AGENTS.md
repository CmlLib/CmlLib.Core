# Repository language

English is the primary language of this repository. Use English for all code,
identifiers, comments, documentation, commit messages, pull request titles
and descriptions, and code reviews.

This rule applies only to this repository and overrides shared instructions
that require a different language for comments.

# Async continuations

`ConfigureAwait.Fody` applies `.ConfigureAwait(false)` by default in the
`CmlLib.Core` project, as configured in `src/FodyWeavers.xml`. Omit redundant
explicit calls to `.ConfigureAwait(false)` in this project.
