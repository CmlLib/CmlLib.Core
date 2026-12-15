# Issue #169 — Version metadata enumeration

The non-generic enumerator exposed dictionary entries. It now delegates to
the generic enumerator so both paths yield the same metadata instances in
insertion order.

A temporary .NET 10 check on Linux confirmed that iterating over `IEnumerable`
with an `IVersionMetadata` loop variable threw `InvalidCastException` before
the fix and returned the original metadata instance afterward. Both existing
enumeration order tests passed. The added regression test was removed on request.
