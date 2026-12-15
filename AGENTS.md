# Repository language

English is the primary language of this repository. Use English for all code,
identifiers, comments, documentation, commit messages, pull request titles
and descriptions, and code reviews.

This rule applies only to this repository and overrides shared instructions
that require a different language for comments.

# Test scope

The `test/` project must test only the CmlLib.Core library under `src/`.

- Do not add tests for examples, benchmarks, or other auxiliary projects.
- Do not reference or link source files from `examples/` or `benchmark/`
  into the test project.
- Verify auxiliary projects through builds or temporary local checks.

# Documentation scope

- Keep documentation concise and focused on decisions and verification results.
- Do not commit standalone verification programs, temporary scripts,
  or example code under `docs/` unless explicitly requested.
- Keep temporary verification code outside the repository.
