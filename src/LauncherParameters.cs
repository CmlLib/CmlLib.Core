using CmlLib.Core.FileExtractors;
using CmlLib.Core.Installers;
using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.Natives;
using CmlLib.Core.Rules;
using CmlLib.Core.VersionLoader;

namespace CmlLib.Core;

/// <summary>
/// Configures the components used by <see cref="MinecraftLauncher"/>.
/// </summary>
/// <remarks>
/// <see cref="CreateDefault()"/> creates the default components with their dependencies.
/// Replacing a property leaves existing components bound to their original dependencies.
/// Replace any components that should use the new dependency as well.
/// </remarks>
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
    /// The default <see cref="JavaFileExtractor"/> keeps its original resolver.
    /// If you replace this property, also replace the Java extractor in <see cref="FileExtractors"/>
    /// with one that uses the same resolver so the launcher can find the Java binary it installs.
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