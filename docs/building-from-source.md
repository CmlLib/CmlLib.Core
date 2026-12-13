# Building from source

When updating the `Microsoft.NETCore.App.Ref` version, delete `src/bin` and `src/obj` before rebuilding.
This refreshes the cached nullable annotations used by the `netstandard2.0` target.
