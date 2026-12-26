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

    public sealed class Context
    {
        private readonly Lazy<IJavaPathResolver> _javaPathResolver;

        internal Context(MinecraftLauncherBuilder builder)
        {
            MinecraftPath = builder.MinecraftPath;
            HttpClient = builder.HttpClient;
            RulesEvaluator = builder.RulesEvaluator;

            var factory = builder._javaPathResolverFactory;
            _javaPathResolver = new Lazy<IJavaPathResolver>(() => factory(this));
        }

        public MinecraftPath MinecraftPath { get; }
        public HttpClient HttpClient { get; }
        public IRulesEvaluator RulesEvaluator { get; }
        public IJavaPathResolver JavaPathResolver => _javaPathResolver.Value;
    }

    private Func<Context, IJavaPathResolver> _javaPathResolverFactory =
        context => new MinecraftJavaPathResolver(context.MinecraftPath);

    private Func<Context, IVersionLoader> _versionLoaderFactory =
        context => new MojangJsonVersionLoaderV2(context.MinecraftPath, context.HttpClient);

    private Func<Context, IGameInstaller> _gameInstallerFactory =
        context => ParallelGameInstaller.CreateAsCoreCount(context.HttpClient);

    private Func<Context, INativeLibraryExtractor> _nativeLibraryExtractorFactory =
        context => new NativeLibraryExtractor(context.RulesEvaluator);

    private Func<Context, DefaultFileExtractors> _fileExtractorsFactory =
        context => DefaultFileExtractors.CreateDefault(
            context.HttpClient,
            context.RulesEvaluator,
            context.JavaPathResolver);

    private Action<DefaultFileExtractors>? _configureFileExtractors;

    public MinecraftLauncherBuilder SetJavaPathResolver(Func<Context, IJavaPathResolver> factory)
    {
        _javaPathResolverFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    public MinecraftLauncherBuilder SetVersionLoader(Func<Context, IVersionLoader> factory)
    {
        _versionLoaderFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    public MinecraftLauncherBuilder SetGameInstaller(Func<Context, IGameInstaller> factory)
    {
        _gameInstallerFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    public MinecraftLauncherBuilder SetNativeLibraryExtractor(Func<Context, INativeLibraryExtractor> factory)
    {
        _nativeLibraryExtractorFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    public MinecraftLauncherBuilder SetFileExtractors(Func<Context, DefaultFileExtractors> factory)
    {
        _fileExtractorsFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    public MinecraftLauncherBuilder ConfigureFileExtractors(Action<DefaultFileExtractors> configure)
    {
        _configureFileExtractors += configure;
        return this;
    }

    public MinecraftLauncher Build()
    {
        var context = new Context(this);
        var extractors = _fileExtractorsFactory(context);
        _configureFileExtractors?.Invoke(extractors);

        var parameters = MinecraftLauncherParameters.CreateEmpty();
        parameters.MinecraftPath = context.MinecraftPath;
        parameters.HttpClient = context.HttpClient;
        parameters.RulesEvaluator = context.RulesEvaluator;
        parameters.JavaPathResolver = context.JavaPathResolver;
        parameters.VersionLoader = _versionLoaderFactory(context);
        parameters.GameInstaller = _gameInstallerFactory(context);
        parameters.NativeLibraryExtractor = _nativeLibraryExtractorFactory(context);
        parameters.FileExtractors = extractors.ToExtractorCollection();

        return new MinecraftLauncher(parameters);
    }
}
