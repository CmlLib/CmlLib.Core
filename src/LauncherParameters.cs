using CmlLib.Core.FileExtractors;
using CmlLib.Core.Installers;
using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.Natives;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;
using CmlLib.Core.VersionLoader;

namespace CmlLib.Core;

public class MinecraftLauncherParameters
{
    public static MinecraftLauncherParameters CreateDefault() => 
        CreateDefault(new MinecraftPath(), HttpUtil.SharedHttpClient.Value);

    public static MinecraftLauncherParameters CreateDefault(MinecraftPath path) =>
        CreateDefault(path, HttpUtil.SharedHttpClient.Value);

    public static MinecraftLauncherParameters CreateDefault(MinecraftPath path, HttpClient httpClient)
    {
        var parameters = new MinecraftLauncherParameters();
        parameters.HttpClient = httpClient;
        parameters.MinecraftPath = path;
        parameters.RulesEvaluator = new RulesEvaluator();
        parameters.VersionLoader = new MojangJsonVersionLoaderV2(path, httpClient);
        parameters.JavaPathResolver = new MinecraftJavaPathResolver(path);
        parameters.GameInstaller = ParallelGameInstaller.CreateAsCoreCount(httpClient);
        parameters.NativeLibraryExtractor = new NativeLibraryExtractor(parameters.RulesEvaluator);
        var extractors = DefaultFileExtractors.CreateDefault(
            httpClient, 
            parameters.RulesEvaluator, 
            parameters.JavaPathResolver);
        parameters.FileExtractors = extractors.ToExtractorCollection();
        parameters._defaults = new ExtractorDefaults(
            parameters.FileExtractors,
            extractors,
            parameters.NativeLibraryExtractor,
            parameters.JavaPathResolver,
            parameters.RulesEvaluator);
        return parameters;
    }

    public static MinecraftLauncherParameters CreateEmpty()
    {
        return new MinecraftLauncherParameters();
    }

    private MinecraftLauncherParameters()
    {

    }

    private sealed record ExtractorDefaults(
        FileExtractorCollection Files,
        DefaultFileExtractors Extractors,
        INativeLibraryExtractor Natives,
        IJavaPathResolver Resolver,
        IRulesEvaluator Rules);

    private ExtractorDefaults? _defaults;

    internal FileExtractorCollection? ResolveFileExtractors()
    {
        if (_defaults == null || FileExtractors != _defaults.Files)
            return FileExtractors;

        if (JavaPathResolver == null || RulesEvaluator == null)
            return FileExtractors;

        var resolverChanged = JavaPathResolver != _defaults.Resolver;
        var rulesChanged = RulesEvaluator != _defaults.Rules;
        if (!resolverChanged && !rulesChanged)
            return FileExtractors;

        // Keep edits to the default collection and leave earlier launchers unchanged.
        var files = new FileExtractorCollection();
        foreach (var extractor in FileExtractors)
        {
            if (resolverChanged && _defaults.Extractors.Java is { } java && extractor == java)
            {
                files.Add(new JavaFileExtractor(HttpClient, JavaPathResolver)
                {
                    JavaManifestServer = java.JavaManifestServer
                });
            }
            else if (rulesChanged && _defaults.Extractors.Library is { } library && extractor == library)
            {
                files.Add(new LibraryFileExtractor(JsonVersionParserOptions.ClientSide, RulesEvaluator)
                {
                    LibraryServer = library.LibraryServer
                });
            }
            else
                files.Add(extractor);
        }
        return files;
    }

    internal INativeLibraryExtractor? ResolveNativeLibraryExtractor()
    {
        if (_defaults == null || NativeLibraryExtractor != _defaults.Natives)
            return NativeLibraryExtractor;

        if (RulesEvaluator != null && RulesEvaluator != _defaults.Rules)
            return new NativeLibraryExtractor(RulesEvaluator);

        return NativeLibraryExtractor;
    }

    private HttpClient? _httpClient;
    public HttpClient HttpClient
    {
        get => _httpClient ??= HttpUtil.SharedHttpClient.Value;
        set => _httpClient = value;
    }

    public MinecraftPath? MinecraftPath { get; set; }
    public IVersionLoader? VersionLoader { get; set; }
    public IJavaPathResolver? JavaPathResolver { get; set; }
    public FileExtractorCollection? FileExtractors { get; set; }
    public IGameInstaller? GameInstaller { get; set; }
    public INativeLibraryExtractor? NativeLibraryExtractor { get; set; }
    public IRulesEvaluator? RulesEvaluator { get; set; }
}