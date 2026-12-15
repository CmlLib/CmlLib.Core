# Issue #140 – Inherited main class

An empty child `mainClass` passed the generic non-null check and hid the parent entry point.
`GetInheritedProperty` now skips null and empty strings and returns the first other value,
including non-string values.

On Linux with .NET 10, the empty-string case returned `""` instead of `example.Main` before
the fix. All four `InheritedPropertyTests` cases passed afterward, covering null and empty
child values, an explicit child override, and a non-string release time. Verification
covered property resolution only.
