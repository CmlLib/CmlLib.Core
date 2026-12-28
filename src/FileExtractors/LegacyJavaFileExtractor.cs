using CmlLib.Core.Internals;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Tasks;
using CmlLib.Core.Files;
using CmlLib.Core.Version;
using System.Text.Json;

namespace CmlLib.Core.FileExtractors;

public class LegacyJavaFileExtractor : IFileExtractor
{
    private readonly HttpClient _httpClient;
    private readonly IJavaPathResolver _javaPathResolver;

    public LegacyJavaFileExtractor(
        HttpClient httpClient, 
        IJavaPathResolver resolver) => 
        (_httpClient, _javaPathResolver) = (httpClient, resolver);

    public JavaVersion JavaVersion = new JavaVersion("m-legacy", "17");

    public async ValueTask<IEnumerable<GameFile>> Extract(
        MinecraftPath path, 
        IVersion version,
        RulesEvaluatorContext rulesContext,
        CancellationToken cancellationToken)
    {
        var javaBinaryPath = _javaPathResolver.GetJavaBinaryPath(JavaVersion, rulesContext);
        if (!File.Exists(javaBinaryPath))
        {
            return new [] { await createTask(rulesContext, cancellationToken) };
        }
        else
        {
            return Enumerable.Empty<GameFile>();
        }
    }

    private async Task<GameFile> createTask(
        RulesEvaluatorContext rulesContext,
        CancellationToken cancellationToken)
    {
        var javaBinaryPath = _javaPathResolver.GetJavaBinaryPath(JavaVersion, rulesContext);
        var javaBinaryDir = _javaPathResolver.GetJavaDirPath(JavaVersion, rulesContext);

        var (javaUrl, sha1) = await getJavaArchiveAsync(rulesContext.OS, cancellationToken);
        if (string.IsNullOrWhiteSpace(sha1))
            throw new InvalidDataException("Legacy Java archive metadata is missing its SHA-1 digest.");

        return new GameFile("jre.lzma")
        {
            Path = Path.Combine(Path.GetTempPath(), "jre.lzma"),
            Hash = sha1.ToLowerInvariant(),
            Url = javaUrl,
            UpdateTask = 
            [
                new LegacyJavaExtractionTask(javaBinaryDir),
                new ChmodTask(NativeMethods.Chmod755, javaBinaryPath)
            ]
        };
    }

    public async Task<string> GetJavaUrlAsync(CancellationToken cancellationToken)
    {
        var archive = await getJavaArchiveAsync(LauncherOSRule.Current, cancellationToken);
        return archive.Url;
    }

    private async Task<(string Url, string? Sha1)> getJavaArchiveAsync(
        LauncherOSRule os,
        CancellationToken cancellationToken)
    {
        using var res = await _httpClient.GetAsync(
            MojangServer.LauncherMeta, 
            HttpCompletionOption.ResponseHeadersRead, 
            cancellationToken);
        var resStr = await res.Content.ReadAsStringAsync();
        using var jsonDocument = JsonDocument.Parse(resStr);
        var jre = jsonDocument.RootElement
            .GetPropertyOrNull(os.Name ?? string.Empty)?
            .GetPropertyOrNull(os.Arch ?? string.Empty)?
            .GetPropertyOrNull("jre");

        var url = jre?.GetPropertyValue("url");
        if (string.IsNullOrEmpty(url))
            throw new PlatformNotSupportedException("Downloading JRE for the requested platform is not supported. Set JavaPath manually.");

        return (url, jre?.GetPropertyValue("sha1"));
    }
}