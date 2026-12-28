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
        var assetIndex = await loadAssetIndex(path, version.AssetIndex, cancellationToken);
        if (assetIndex == null)
            return Enumerable.Empty<GameFile>();

        return Extractor.ExtractTasksFromAssetIndex(
            assetIndex, 
            path, 
            AssetServer,
            dispose: true);
    }

    private async ValueTask<IAssetIndex?> loadAssetIndex(
        MinecraftPath path, MFileMetadata? assets, CancellationToken cancellationToken)
    {
        if (assets == null ||
            string.IsNullOrEmpty(assets?.Id))
            return null;

        var indexFilePath = path.GetIndexFilePath(assets.Id);
        // ID-only profiles have no digest to verify the cache and no URL to refresh it.
        var idOnly = string.IsNullOrEmpty(assets.Sha1) && string.IsNullOrEmpty(assets.Url);
        if ((idOnly && File.Exists(indexFilePath)) ||
            IOUtil.CheckFileValidation(indexFilePath, assets.Sha1))
        {
            using var local = File.OpenRead(indexFilePath);
            try
            {
                var localJson = await JsonDocument.ParseAsync(local, cancellationToken: cancellationToken);
                return new JsonAssetIndex(assets.Id, localJson);
            }
            catch (JsonException) when (idOnly)
            {
                // Skip invalid cached JSON so installation can continue with any parent version.
                return null;
            }
        }

        if (string.IsNullOrEmpty(assets.Url))
            return null;

        IOUtil.CreateParentDirectory(indexFilePath);
        using var response = await httpClient.GetAsync(
            assets.Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var piped = new PipedStream(stream, File.Create(indexFilePath), writeToEndOnClose: true);
        var json = await JsonDocument.ParseAsync(piped, cancellationToken: cancellationToken);
        return new JsonAssetIndex(assets.Id, json);
    }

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
