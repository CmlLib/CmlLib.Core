# WinForms JVM overrides (#176)

The process builder treats any non-null override collection as a replacement.
The form now leaves it unset for empty or whitespace-only text and passes
nonblank text to the existing command-line parser unchanged.

## Regression check

Build the WinForms sample and inspect the launch arguments with a profile
that supplies `--enable-native-access=ALL-UNNAMED` and an extra JVM argument
of `-Dcustom=true`.

- With an empty override or only spaces and tabs, expect both arguments.
- With `-Doverride=true`, expect that property and neither of the above.

The sample built on Linux with .NET 10. All three cases passed in a temporary
harness using the form's argument assignments and the real process builder
with a synthetic profile. The core tests do not reference the Windows form.
The UI was not run.
