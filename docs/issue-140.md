# Issue #140 – Inherited property lookup

The initial proposal skipped empty strings so a child could inherit its parent's
main class. The final decision preserves the behavior on dev. The original
non-null check already returned empty strings, so the string check was redundant.
Only null continues the lookup.

All four InheritedPropertyTests passed on .NET 10 Linux. They cover a null child
main class, empty and nonempty overrides, and a non-string release time.
