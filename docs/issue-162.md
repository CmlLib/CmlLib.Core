# Preserve JVM classpath overrides (#162)

The builder appended a generated `-cp` after explicit `-classpath` and
`--class-path` arguments, overriding the caller's path. Check all three
keys before adding the default so the caller's spelling and value survive.

On Linux with .NET 10, both alias cases failed before the fix. All four
`ClasspathTests` cases passed afterward, including the existing `-cp`
and missing-classpath behavior. These tests inspect the built arguments
without launching Java.
