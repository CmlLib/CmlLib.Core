# Asset index lifetime during single-pass enumeration

The sequences discussed in #150 are intentionally lazy and single-pass.
The initial array conversion was reverted to preserve that behavior.
Java already scopes its document to the iterator.

Once asset enumeration starts, a finally block releases an owned index on
completion, early disposal of the enumerator, or extraction failure.
With dispose set to false, the caller retains ownership.

On Linux with .NET 10, early termination with First and extraction failure
both left the index undisposed before the fix. All seven cases in
AssetIndexDisposalTests and AssetFileExtractorTests passed after the fix.
