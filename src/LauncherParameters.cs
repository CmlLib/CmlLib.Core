using CmlLib.Core.FileExtractors;
using CmlLib.Core.Installers;
using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.Natives;
using CmlLib.Core.Rules;
using CmlLib.Core.VersionLoader;

namespace CmlLib.Core;

public class MinecraftLauncherParameters
{
    /// <summary>
    /// Creates the default launcher components using the default Minecraft path and shared HTTP client.
    /// </summary>
    /// <remarks>
    /// Replacing a property later does not update the default components that depend on it.
    /// <para>
    /// For example, if you replace <see cref="JavaPathResolver"/> alone, the launcher uses
    /// the new resolver to find Java at launch, but the default <see cref="JavaFileExtractor"/>
    /// still uses the original resolver for installation. To keep both paths consistent,
    /// replace the extractor with one that uses the new resolver.
    /// </para>
    /// </remarks>
    public static MinecraftLauncherParameters CreateDefault() => 
        CreateDefault(new MinecraftPath(), HttpUtil.SharedHttpClient.Value);

    /// <summary>
    /// Creates the default launcher components using the specified Minecraft path and shared HTTP client.
    /// </summary>
    /// <remarks>
    /// Replacing a property later does not update the default components that depend on it.
    /// <para>
    /// For example, if you replace <see cref="JavaPathResolver"/> alone, the launcher uses
    /// the new resolver to find Java at launch, but the default <see cref="JavaFileExtractor"/>
    /// still uses the original resolver for installation. To keep both paths consistent,
    /// replace the extractor with one that uses the new resolver.
    /// </para>
    /// </remarks>
    public static MinecraftLauncherParameters CreateDefault(MinecraftPath path) =>
        CreateDefault(path, HttpUtil.SharedHttpClient.Value);

    /// <summary>
    /// Creates the default launcher components using the specified Minecraft path and HTTP client.
    /// </summary>
    /// <remarks>
    /// Replacing a property later does not update the default components that depend on it.
    /// <para>
    /// For example, if you replace <see cref="JavaPathResolver"/> alone, the launcher uses
    /// the new resolver to find Java at launch, but the default <see cref="JavaFileExtractor"/>
    /// still uses the original resolver for installation. To keep both paths consistent,
    /// replace the extractor with one that uses the new resolver.
    /// </para>
    /// </remarks>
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
        return parameters;
    }

    public static MinecraftLauncherParameters CreateEmpty()
    {
        return new MinecraftLauncherParameters();
    }

    private MinecraftLauncherParameters()
    {

    }

    private HttpClient? _httpClient;
    /// <summary>
    /// Gets or sets the HTTP client.
    /// </summary>
    /// <remarks>
    /// Pass the client to <see cref="CreateDefault(MinecraftPath, HttpClient)"/> to configure
    /// all default components. Replacing this property later leaves the default
    /// <see cref="VersionLoader"/>, <see cref="GameInstaller"/>, <see cref="AssetFileExtractor"/>,
    /// and <see cref="JavaFileExtractor"/> using the original client.
    /// </remarks>
    public HttpClient HttpClient
    {
        get => _httpClient ??= HttpUtil.SharedHttpClient.Value;
        set => _httpClient = value;
    }

    /// <summary>
    /// Gets or sets the Minecraft file and directory paths.
    /// </summary>
    /// <remarks>
    /// Pass the path to <see cref="CreateDefault(MinecraftPath)"/> to configure the default
    /// <see cref="VersionLoader"/> and <see cref="JavaPathResolver"/>. Both continue to use
    /// the original path if you replace this property later.
    /// </remarks>
    public MinecraftPath? MinecraftPath { get; set; }
    public IVersionLoader? VersionLoader { get; set; }
    /// <summary>
    /// Gets or sets the resolver for Java installation and executable paths.
    /// </summary>
    /// <remarks>
    /// If you replace this property alone, the launcher may install Java in one directory
    /// and look for it in another at launch. To keep the paths consistent, replace the
    /// <see cref="JavaFileExtractor"/> in <see cref="FileExtractors"/> with one that uses
    /// the same resolver.
    /// </remarks>
    public IJavaPathResolver? JavaPathResolver { get; set; }
    public FileExtractorCollection? FileExtractors { get; set; }
    public IGameInstaller? GameInstaller { get; set; }
    public INativeLibraryExtractor? NativeLibraryExtractor { get; set; }
    /// <summary>
    /// Gets or sets the evaluator for operating system and feature rules.
    /// </summary>
    /// <remarks>
    /// The default <see cref="LibraryFileExtractor"/> and <see cref="NativeLibraryExtractor"/>
    /// keep their original evaluator. If you replace this property, also replace both extractors
    /// with ones that use the same evaluator to apply rules consistently during installation and launch.
    /// </remarks>
    public IRulesEvaluator? RulesEvaluator { get; set; }
}