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

# Commit messages

Follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/)
for all commit messages, including squash and release merge commits.
Use `type: description` or `type(scope): description`. Choose the type that
matches the change, such as `feat`, `fix`, `refactor`, `docs`, or `test`.

# Pull requests and releases

- Squash merge regular pull requests into `dev`.
- For a release, open a pull request from `dev` to `master` and merge it with
  **Create a merge commit** to preserve the development history.
- Tag the resulting merge commit on `master` using
  [Semantic Versioning](https://semver.org/) with the repository's `v` prefix
  (`vMAJOR.MINOR.PATCH`, for example `v4.2.0`).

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
