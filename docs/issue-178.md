# Keep WinForms version sorting after Save and Close (#178)

The main form keeps the accepted option for its lifetime. Until the first save,
the list uses the collection's original order. Preview builds a separate option.
Only a successful save replaces the active option and rebuilds the list from
the loaded versions. Refresh applies the same option to newly loaded versions.

## Verification

The WinForms sample cross-built on Linux with zero warnings or errors.
The existing `VersionMetadataCollectionTest.keep_enumeration_order` test passed.
The core test project does not reference the Windows sample.

Manual regression checks for Windows (not run on Linux)

1. Select a non-latest version. Preview a different order and choose Save and Close.
   Check that the main list matches the preview and retains the selection.
2. Refresh and reopen the dialog. Check the order, selection and saved controls.
3. Preview another order and dismiss the dialog with X. Check that the main list
   and the next dialog still use the saved order.
4. Exclude the selected type and save. Expect the latest release if visible,
   otherwise the first visible version. Exclude all types and expect blank text.
