# Issue #169 — Version metadata enumeration

The non-generic enumerator exposed dictionary entries. It now delegates to
the generic enumerator so both paths yield the same metadata instances in
insertion order.

On Linux with .NET 10, the new typed loop over `IEnumerable` reproduced
`InvalidCastException` before the fix. After the fix, the identity and order
regression test and both existing enumeration order tests passed.
