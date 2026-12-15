# Preserving installed loader profiles (#167)

Fabric and Quilt now write to a unique sibling file so an interrupted reinstall
cannot truncate the installed profile. The helper parses the staged bytes as a
JSON object, closes the stream, then replaces the destination or moves the file
into place on first install. It removes the temporary file on failure.

The write callback preserves the response bytes. When integrating #212, pass
the shared LoaderProfile.InstallAsync JSON writer and flush operation into
LoaderProfileFile.WriteAsync after setting the alias.

Both LoaderProfileWriteTests cases passed on Linux with .NET 10 using local
HTTP fixtures. They check first install, byte preservation after an IOException
and truncated JSON, cleanup, and successful replacement. The netstandard2.0
build passed. Windows file replacement was not exercised.
