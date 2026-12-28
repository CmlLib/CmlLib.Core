# Fabric and Quilt profile aliases (#166)

Local discovery uses the directory name, while native extraction uses the
downloaded profile ID. Two aliases of the same profile can therefore share a
native directory. Rewriting the ID also affected JAR fallback and required
parsing and reserializing every profile, including default installations.

Both installers now copy the original response unchanged. The public
three- and four-argument overloads accepting `versionName` remain callable
for compatibility and emit CS0618. Each installer groups these overloads
in `#region Obsolete` at the end of the class. Use the corresponding overload without
`versionName`. Default installations call a private method directly.

This deprecation leaves existing aliases and their shared native paths intact.
The four offline LoaderProfileTests passed on .NET 10 Linux, checking warning
attributes and byte preservation across all eight overloads. The .NET Standard
2.0 build also passed with CS0618 treated as an error.
