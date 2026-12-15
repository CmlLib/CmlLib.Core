# WinForms options editor (#177)

The visible rows are the source of truth for the last successfully loaded
path. Loading replaces them and dismisses any pending edit. Edit and Reset
use the original row even if selection changes. Save builds a fresh model
so deleted rows cannot return.

The current writer does not truncate shorter output. Saving to an empty
temporary file and copying over the target avoids stale bytes. When
integrating PR #136, enumerate its Entries property and use its truncating
Save(path) directly. Keep the row replacement and fresh model.

## Regression checks

1. Open A containing `a:1`. Start editing it, then load B containing
   `b:longvalue` and `c:2` on separate lines. Only B's rows should remain
   and the edit panel should close.
2. Edit b, select c, change the value and press Reset. Expect `longvalue`.
   Enter `3` and confirm. Remove c. Type A's path without loading and save.
   Reopen B and expect only `b:3`. A should still contain `a:1`.
3. Start editing b, remove it and save. Expect a closed panel and empty B.

The sample built on Linux with .NET 10. A local harness ran the handlers
with stand-in controls and verified the file contents and panel state.
The existing test project targets cross-platform .NET and does not reference
the sample. Native WinForms interaction still needs a Windows check.
