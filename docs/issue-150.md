# Asset index lifetime during single-pass enumeration

The sequences discussed in #150 are intentionally lazy and single-pass.
The initial array conversion was reverted to preserve that behavior.
Java already scopes its document to the iterator.

Once asset enumeration starts, a finally block releases an owned index on
completion, early disposal of the enumerator, or extraction failure.
With dispose set to false, the caller retains ownership.

The single regression test checks that First releases the owned index.
Before the fix, early termination left it undisposed. The regression test
and three existing asset extraction tests passed on Linux with .NET 10.
