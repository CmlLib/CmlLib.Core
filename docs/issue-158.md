# Launch-specific libraries (#158)

The combined operation previously selected files and natives before applying launch
features. It now uses one context for installation, native extraction, Java lookup
and argument building. Standalone installation and Java path queries still use
launcher defaults. Both version-specific and fallback Java lookup need the launch
context because a custom resolver can select runtime directories by feature.

`MLaunchOption.CreateRulesContext` combines launcher features, explicit features
and the flags returned by `getInferredFeatures()`. Computing this once avoids
enumerating the caller's feature sequence again after installation.

The initial `CreateProcess(context)` overload repeated the constructor argument
and allowed process creation and argument building to use different contexts.
We removed it so both methods use the constructor context. Direct builder callers
who relied on automatic merging must now pass
`launchOption.CreateRulesContext(baseContext)` to the constructor.
`MinecraftLauncher` handles this step for its callers.

The original regression failed on 6132e94 because installation omitted the optional
library. During review, both Java lookup cases failed with missing launch features.
All four focused cases passed after the changes on .NET 10 Linux. They cover
launcher feature preservation, a single enumeration, installer input, native
extractor context, classpath, standalone extraction, direct builder calls and
Java lookup. The tests use mocks and do not download files or run Java.

Run with `dotnet test --project test --filter-class CmlLib.Core.Test.ProcessBuilder.LaunchFeatureTests`.
