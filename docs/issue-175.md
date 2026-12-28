# WinForms sign-out (#175)

Startup and successful browser sign-out now share the same offline session reset.
Launch reads the username, UUID, access token and XUID from the form, so the reset
updates all four fields. A failed sign-out leaves the selection intact.

The sample built on Linux with zero warnings or errors. A temporary C# harness
ran the extracted logout and reset methods with stubbed dependencies. All four
fields stayed unchanged while pending and after failure, and matched the offline
session after success. The existing tests target the core library only.

For a Windows regression check, sign in, complete browser logout and confirm
the fields reflect a fresh offline session for `cmltester123` before launching.
Repeat with a sign-out error and confirm all four signed-in values remain.
The live browser and UI checks were not run on Linux.
