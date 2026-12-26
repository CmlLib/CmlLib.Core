using CmlLib.Core.FileExtractors;
using CmlLib.Core.Installers;
using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.Natives;
using CmlLib.Core.Rules;
using CmlLib.Core.VersionLoader;

namespace CmlLib.Core;

public sealed class MinecraftLauncherBuilder
{
    public MinecraftPath MinecraftPath { get; set; } = new();
    public HttpClient HttpClient { get; set; } = HttpUtil.SharedHttpClient.Value;
    public IRulesEvaluator RulesEvaluator { get; set; } = new RulesEvaluator();

    public Func<MinecraftPath, IJavaPathResolver> JavaPathResolverFactory { get; set; } =
        path => new MinecraftJavaPathResolver(path);

    public Func<MinecraftPath, HttpClient, IVersionLoader> VersionLoaderFactory { get; set; } =
        (path, client) => new MojangJsonVersionLoaderV2(path, client);

    public Func<HttpClient, IGameInstaller> GameInstallerFactory { get; set; } =
        ParallelGameInstaller.CreateAsCoreCount;

    public Func<IRulesEvaluator, INativeLibraryExtractor> NativeLibraryExtractorFactory { get; set; } =
        rules => new NativeLibraryExtractor(rules);

    public Func<HttpClient, IRulesEvaluator, IJavaPathResolver, DefaultFileExtractors> FileExtractorsFactory { get; set; } =
        DefaultFileExtractors.CreateDefault;

    private Action<DefaultFileExtractors>? _configureFileExtractors;

    public MinecraftLauncherBuilder ConfigureFileExtractors(Action<DefaultFileExtractors> configure)
    {
        _configureFileExtractors += configure;
        return this;
    }

    public MinecraftLauncher Build()
    {
        var path = MinecraftPath;
        var client = HttpClient;
        var rules = RulesEvaluator;
        var resolver = JavaPathResolverFactory(path);

        var extractors = FileExtractorsFactory(client, rules, resolver);
        _configureFileExtractors?.Invoke(extractors);

        var parameters = MinecraftLauncherParameters.CreateEmpty();
        parameters.MinecraftPath = path;
        parameters.HttpClient = client;
        parameters.RulesEvaluator = rules;
        parameters.JavaPathResolver = resolver;
        parameters.VersionLoader = VersionLoaderFactory(path, client);
        parameters.GameInstaller = GameInstallerFactory(client);
        parameters.NativeLibraryExtractor = NativeLibraryExtractorFactory(rules);
        parameters.FileExtractors = extractors.ToExtractorCollection();

        return new MinecraftLauncher(parameters);
    }
}
