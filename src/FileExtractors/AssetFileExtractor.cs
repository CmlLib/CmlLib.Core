using CmlLib.Core.Files;
using CmlLib.Core.Internals;
using CmlLib.Core.Rules;
using CmlLib.Core.Tasks;
using CmlLib.Core.Version;
using System.Text.Json;

namespace CmlLib.Core.FileExtractors;

public class AssetFileExtractor : IFileExtractor
{
    private readonly HttpClient httpClient;

    public AssetFileExtractor(HttpClient client)
    {
        this.httpClient = client;
    }

    public string AssetServer { get; set; } = MojangServer.ResourceDownload;

    public async ValueTask<IEnumerable<GameFile>> Extract(
        MinecraftPath path,
        IVersion version,
        RulesEvaluatorContext rulesContext,
        CancellationToken cancellationToken)
    {
        var assetIndex = await loadAssetIndex(path, version.AssetIndex);
        if (assetIndex == null)
            return Enumerable.Empty<GameFile>();

        return Extractor.ExtractTasksFromAssetIndex(
            assetIndex, 
            path, 
            AssetServer,
            dispose: true);
    }

    private async ValueTask<IAssetIndex?> loadAssetIndex(MinecraftPath path, MFileMetadata? assets)
    {
        if (assets == null ||
            string.IsNullOrEmpty(assets?.Id))
            return null;

        var indexFilePath = path.GetIndexFilePath(assets.Id);
        var expectedHash = assets.GetSha1();
        var hasHash = !string.IsNullOrEmpty(expectedHash);
        var hasUrl = !string.IsNullOrEmpty(assets.Url);

        if (canUseLocalIndex(indexFilePath, expectedHash, hasUrl))
        {
            using var local = File.OpenRead(indexFilePath);
            try
            {
                var json = await JsonDocument.ParseAsync(local);
                if (!hasHash && !hasAssetObjects(json.RootElement))
                {
                    json.Dispose();
                    return null;
                }

                return new JsonAssetIndex(assets.Id, json);
            }
            catch (JsonException) when (!hasHash)
            {
                return null;
            }
        }

        if (!hasUrl)
            return null;

        IOUtil.CreateParentDirectory(indexFilePath);
        var temporaryPath = indexFilePath + "." + Path.GetRandomFileName();
        try
        {
            using (var download = await httpClient.GetStreamAsync(assets.Url))
            using (var output = File.Create(temporaryPath))
                await download.CopyToAsync(output);

            if (hasHash && !matchesHash(temporaryPath, expectedHash!))
                throw new InvalidDataException($"SHA-1 mismatch for asset index '{assets.Id}'.");

            JsonDocument json;
            using (var input = File.OpenRead(temporaryPath))
                json = await JsonDocument.ParseAsync(input);

            if (File.Exists(indexFilePath))
                File.Replace(temporaryPath, indexFilePath, null);
            else
                File.Move(temporaryPath, indexFilePath);

            return new JsonAssetIndex(assets.Id, json);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static bool canUseLocalIndex(string path, string? expectedHash, bool hasUrl)
    {
        if (!File.Exists(path))
            return false;

        if (!string.IsNullOrEmpty(expectedHash))
            return matchesHash(path, expectedHash);

        return !hasUrl;
    }

    private static bool hasAssetObjects(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object &&
        root.TryGetProperty("objects", out var objects) &&
        objects.ValueKind == JsonValueKind.Object;

    private static bool matchesHash(string path, string expectedHash) =>
        string.Equals(IOUtil.ComputeFileSHA1(path), expectedHash, StringComparison.OrdinalIgnoreCase);

    public static class Extractor
    {
        public static IEnumerable<GameFile> ExtractTasksFromAssetIndex(
            IAssetIndex assetIndex, MinecraftPath path, string assetServer, bool dispose)
        {
            try
            {
                if (assetServer.Last() != '/')
                    assetServer += '/';

                foreach (var assetObject in assetIndex.EnumerateAssetObjects())
                {
                    var hashName = assetObject.Hash.Substring(0, 2) + "/" + assetObject.Hash;
                    var hashPath = IOUtil.NormalizePath(Path.Combine(path.GetAssetObjectPath(assetIndex.Id), hashName));

                    var copyPath = new List<string>(2);
                    if (assetIndex.IsVirtual)
                        copyPath.Add(IOUtil.NormalizePath(Path.Combine(path.GetAssetLegacyPath(assetIndex.Id), assetObject.Name)));
                    if (assetIndex.MapToResources)
                        copyPath.Add(IOUtil.NormalizePath(Path.Combine(path.Resource, assetObject.Name)));

                    yield return new GameFile(assetObject.Name)
                    {
                        Path = hashPath,
                        Hash = assetObject.Hash,
                        Size = assetObject.Size,
                        Url = assetServer + hashName,
                        UpdateTask = copyPath.Select(path => new FileCopyTask(path))
                    };
                }
            }
            finally
            {
                if (dispose && assetIndex is IDisposable disposableAssetIndex)
                    disposableAssetIndex.Dispose();
            }
        }
    }
}
