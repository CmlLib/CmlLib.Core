using System.Text.Json;
using CmlLib.Core.Internals;
using CmlLib.Core.VersionMetadata;

namespace CmlLib.Core.VersionLoader;

public class MojangJsonVersionLoaderV2 : IVersionLoader
{
    private readonly HttpClient _httpClient;
    private readonly string _endpoint;
    private readonly LocalJsonVersionLoader _localLoader;
    private readonly string _localManifestPath;

    public MojangJsonVersionLoaderV2(MinecraftPath path, HttpClient httpClient) :
        this(path, httpClient, MojangServer.VersionV2)
    {

    }

    public MojangJsonVersionLoaderV2(MinecraftPath path, HttpClient httpClient, string endpoint)
    {
        _httpClient = httpClient;
        _endpoint = endpoint;
        _localLoader = new LocalJsonVersionLoader(path);
        _localManifestPath = Path.Combine(path.Versions, "version_manifest_v2.json");
    }

    public bool UseLocalManifestWhenError { get; set; } = false;

    public async ValueTask<VersionMetadataCollection> GetVersionMetadatasAsync(CancellationToken cancellationToken = default)
    {
        var localVersions = _localLoader.GetVersionNameAndPaths();
        var localVersionDict = localVersions.ToDictionary(nameAndPath => nameAndPath.Item1, nameAndPath => nameAndPath.Item2);
        var mojangVersions = await getManifest(cancellationToken);

        var vanillaVersions = new List<IVersionMetadata>();
        foreach (var mojangVersion in mojangVersions?.Versions ?? [])
        {
            string id;
            if (!string.IsNullOrEmpty(mojangVersion.Id))
                id = mojangVersion.Id;
            else if (!string.IsNullOrEmpty(mojangVersion.Name))
                id = mojangVersion.Name;
            else
                continue;

            if (localVersionDict.TryGetValue(id, out var localVersion))
            {
                localVersionDict.Remove(id);
                var valid = IOUtil.CheckFileValidation(localVersion, mojangVersion.Sha1);
                if (valid)
                {
                    vanillaVersions.Add(new LocalVersionMetadata(mojangVersion, localVersion));
                }
                else
                {
                    vanillaVersions.Add(new MojangVersionMetadata(mojangVersion, _httpClient));
                }
            }
            else
            {
                vanillaVersions.Add(new MojangVersionMetadata(mojangVersion, _httpClient));
            }
        }

        var remainLocalVersions = localVersionDict
            .Where(kv => !string.IsNullOrEmpty(kv.Key))
            .Select(nameAndPath =>
            {
                var model = new JsonVersionMetadataModel
                {
                    Id = nameAndPath.Key,
                    Type = "local"
                };
                return new LocalVersionMetadata(model, nameAndPath.Value);
            });

        // 1. custom local versions
        // 2. vanilla versions
        return new VersionMetadataCollection(
            remainLocalVersions.Concat(vanillaVersions),
            mojangVersions?.Latest?.Release,
            mojangVersions?.Latest?.Snapshot
        );
    }

    private async Task<JsonVersionManifestModel?> getManifest(CancellationToken cancellationToken)
    {
        using var piped = await tryGetRemoteManifestStream(cancellationToken);
        if (piped == null)
        {
            using var local = File.OpenRead(_localManifestPath);
            return await parseManifest(local, cancellationToken);
        }

        var manifest = await parseManifest(piped, cancellationToken);
        await piped.CompleteAsync(cancellationToken);
        return manifest;
    }

    private async Task<PipedStream?> tryGetRemoteManifestStream(CancellationToken cancellationToken)
    {
        try
        {
            return await getManifestStream(cancellationToken);
        }
        catch (HttpRequestException) when (UseLocalManifestWhenError)
        {
            return null;
        }
    }

    private static ValueTask<JsonVersionManifestModel?> parseManifest(
        Stream stream, CancellationToken cancellationToken)
    {
        return JsonSerializer.DeserializeAsync(
            stream, VersionJsonSerializerContext.Default.JsonVersionManifestModel, cancellationToken);
    }

    private async Task<PipedStream> getManifestStream(CancellationToken cancellationToken)
    {
        var res = await _httpClient.GetAsync(_endpoint, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        try
        {
            res.EnsureSuccessStatusCode();
            var resStream = await res.Content.ReadAsStreamAsync(cancellationToken);

            IOUtil.CreateParentDirectory(_localManifestPath);
            var saveTo = File.Create(_localManifestPath);
            return new PipedStream(resStream, saveTo);
        }
        catch
        {
            res.Dispose();
            throw;
        }
    }
}
