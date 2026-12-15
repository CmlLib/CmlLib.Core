using System.Text.Json;
using System.Text.Json.Nodes;
using CmlLib.Core.Internals;

namespace CmlLib.Core.ModLoaders;

internal static class LoaderProfile
{
    public static async Task<string> InstallAsync(Stream profileStream, MinecraftPath installTo, string versionName)
    {
        var profile = await JsonNode.ParseAsync(profileStream) as JsonObject
            ?? throw new JsonException("Expected a loader profile object.");
        profile["id"] = versionName;

        var versionJsonPath = installTo.GetVersionJsonPath(versionName);
        IOUtil.CreateParentDirectory(versionJsonPath);
        using var file = File.Create(versionJsonPath);
        using var writer = new Utf8JsonWriter(file);
        profile.WriteTo(writer);
        await writer.FlushAsync();
        return versionName;
    }
}
