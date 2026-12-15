using System.Text.Json;

namespace CmlLib.Core.ModLoaders;

internal static class LoaderProfileFile
{
    public static async Task WriteAsync(string path, Stream profileStream)
    {
        var temporaryPath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
        var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        try
        {
            using (file)
            {
                await profileStream.CopyToAsync(file);
                file.Position = 0;
                using var profile = await JsonDocument.ParseAsync(file);
                if (profile.RootElement.ValueKind != JsonValueKind.Object)
                    throw new JsonException("Expected a loader profile object.");
            }

            if (File.Exists(path))
                File.Replace(temporaryPath, path, null);
            else
                File.Move(temporaryPath, path);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
