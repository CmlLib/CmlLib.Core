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
        parameters._defaultFiles = parameters.FileExtractors;
        parameters._defaultJava = extractors.Java;
        parameters._defaultLibrary = extractors.Library;
        parameters._defaultNatives = parameters.NativeLibraryExtractor;
        parameters._defaultResolver = parameters.JavaPathResolver;
        parameters._defaultRules = parameters.RulesEvaluator;
        return parameters;
    }

    public static MinecraftLauncherParameters CreateEmpty()
    {
        return new MinecraftLauncherParameters();
    }

    private MinecraftLauncherParameters()
    {

    }

    private FileExtractorCollection? _defaultFiles;
    private JavaFileExtractor? _defaultJava;
    private LibraryFileExtractor? _defaultLibrary;
    private INativeLibraryExtractor? _defaultNatives;
    private IJavaPathResolver? _defaultResolver;
    private IRulesEvaluator? _defaultRules;

    internal FileExtractorCollection? ResolveFileExtractors()
    {
        if (JavaPathResolver == null || RulesEvaluator == null ||
            FileExtractors == null || FileExtractors != _defaultFiles ||
            (JavaPathResolver == _defaultResolver && RulesEvaluator == _defaultRules))
            return FileExtractors;

        // Keep edits to the default collection and leave earlier launchers unchanged.
        var files = new FileExtractorCollection();
        foreach (var extractor in FileExtractors)
        {
            if (_defaultJava != null && extractor == _defaultJava && JavaPathResolver != _defaultResolver)
            {
                files.Add(new JavaFileExtractor(HttpClient, JavaPathResolver)
                {
                    JavaManifestServer = _defaultJava.JavaManifestServer
                });
            }
            else if (_defaultLibrary != null && extractor == _defaultLibrary && RulesEvaluator != _defaultRules)
            {
                files.Add(new LibraryFileExtractor(JsonVersionParserOptions.ClientSide, RulesEvaluator)
                {
                    LibraryServer = _defaultLibrary.LibraryServer
                });
            }
            else
                files.Add(extractor);
        }
        return files;
    }

    internal INativeLibraryExtractor? ResolveNativeLibraryExtractor()
    {
        if (_defaultNatives != null && NativeLibraryExtractor == _defaultNatives &&
            RulesEvaluator != null && RulesEvaluator != _defaultRules)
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