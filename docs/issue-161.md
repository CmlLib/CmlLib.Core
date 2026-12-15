# Legacy game arguments (#161)

Use the shared command-line parser before interpolation to keep quoted values
together and ignore repeated separators. Each token still gets its own
`MArgument`. Modern arrays and inheritance are unchanged.

Merge #183 first to preserve Windows path separators in the shared parser.
This branch starts from dev at 6132e94 and excludes that fix.

The quoted title regression failed before the change. All seven tests in
`LegacyGameArgumentsTests` and `JsonArgumentParserTests` passed afterward
on Linux with .NET 10. Combined behavior with #183 was not tested.
