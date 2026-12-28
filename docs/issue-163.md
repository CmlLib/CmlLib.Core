# macOS Dock arguments (#163)

Pass each Dock option and its value together using `-Xdock:name=<name>` and
`-Xdock:icon=<path>`. The existing command builder quotes the whole argument
when it contains spaces and keeps the first value for each key.

Both DockArgumentTests cases failed before the fix and passed afterward on
Linux with .NET 10 and a simulated macOS context. They check token boundaries
with and without spaces, repeated options, and the following main class.
No macOS JVM was launched.
