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

    public record DependencyContext
    {
        internal DependencyContext(MinecraftLauncherBuilder builder)
        {
            MinecraftPath = builder.MinecraftPath;
            HttpClient = builder.HttpClient;
            RulesEvaluator = builder.RulesEvaluator;
        }

        public MinecraftPath MinecraftPath { get; }
        public HttpClient HttpClient { get; }
        public IRulesEvaluator RulesEvaluator { get; }
    }

    public sealed record ComponentContext : DependencyContext
    {
        internal ComponentContext(DependencyContext dependencies, IJavaPathResolver resolver) : base(dependencies)
        {
            JavaPathResolver = resolver;
        }

        public IJavaPathResolver JavaPathResolver { get; }
    }

    public Func<DependencyContext, IJavaPathResolver> JavaPathResolverFactory { get; set; } =
        context => new MinecraftJavaPathResolver(context.MinecraftPath);

    public Func<ComponentContext, IVersionLoader> VersionLoaderFactory { get; set; } =
        context => new MojangJsonVersionLoaderV2(context.MinecraftPath, context.HttpClient);

    public Func<ComponentContext, IGameInstaller> GameInstallerFactory { get; set; } =
        context => ParallelGameInstaller.CreateAsCoreCount(context.HttpClient);

    public Func<ComponentContext, INativeLibraryExtractor> NativeLibraryExtractorFactory { get; set; } =
        context => new NativeLibraryExtractor(context.RulesEvaluator);

    public Func<ComponentContext, DefaultFileExtractors> FileExtractorsFactory { get; set; } =
        context => DefaultFileExtractors.CreateDefault(
            context.HttpClient,
            context.RulesEvaluator,
            context.JavaPathResolver);

    private Action<DefaultFileExtractors>? _configureFileExtractors;

    public MinecraftLauncherBuilder ConfigureFileExtractors(Action<DefaultFileExtractors> configure)
    {
        _configureFileExtractors += configure;
        return this;
    }

    public MinecraftLauncher Build()
    {
        var dependencies = new DependencyContext(this);
        var resolver = JavaPathResolverFactory(dependencies);
        var context = new ComponentContext(dependencies, resolver);
        var extractors = FileExtractorsFactory(context);
        _configureFileExtractors?.Invoke(extractors);

        var parameters = MinecraftLauncherParameters.CreateEmpty();
        parameters.MinecraftPath = context.MinecraftPath;
        parameters.HttpClient = context.HttpClient;
        parameters.RulesEvaluator = context.RulesEvaluator;
        parameters.JavaPathResolver = context.JavaPathResolver;
        parameters.VersionLoader = VersionLoaderFactory(context);
        parameters.GameInstaller = GameInstallerFactory(context);
        parameters.NativeLibraryExtractor = NativeLibraryExtractorFactory(context);
        parameters.FileExtractors = extractors.ToExtractorCollection();

        return new MinecraftLauncher(parameters);
    }
}
