# WinForms option removal (#177)

PR #136 already handles switching files, editing and saving. Remove now
updates the loaded model, closes any edit for the deleted key and refreshes
the rows. The model exposes read-only entries, so GameOptionsFile.Remove
provides the missing operation. It removes all parsed occurrences of the
exact key to prevent an older value from resurfacing after reload.

All 45 GameOptionsFileTests passed, including a save and reload check for
duplicates, empty values, case differences and unparsed lines. The WinForms
build passed without warnings. An external Linux harness with stand-in
controls verified switching files, deleting during an edit and reloading
after saving. Native Windows interaction remains unverified.
