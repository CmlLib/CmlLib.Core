# Launch-specific libraries (#158)

The combined operation previously selected files and natives before applying launch
features. It now snapshots launcher features, explicit options and inferred flags
once and passes that context through installation, native extraction and argument
building. Standalone installation still uses launcher defaults. The feature merge and
inferred flags belong to `MLaunchOption` because they depend on its properties
and installation needs them before process construction.

To avoid new internal members, callers can use the public
`MLaunchOption.CreateRulesContext` method and pass its result to the new
`MinecraftProcessBuilder.CreateProcess(RulesEvaluatorContext)` overload.
The existing parameterless method still applies launch features automatically.

The local profile regression failed on 6132e94 because installation omitted the
optional library. The focused test passed on .NET 10 Linux with the fix. It checks
the installer input, native extractor context, classpath, single enumeration and
subsequent standalone extraction. The test uses mocks for installation and native
extraction and does not download files or start Java.

Run with `dotnet test --project test --filter-class CmlLib.Core.Test.ProcessBuilder.LaunchFeatureTests`.
