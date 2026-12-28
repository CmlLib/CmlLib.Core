using System.Security.Cryptography;
using CmlLib.Core.Internals;

namespace CmlLib.Core.VersionMetadata;

public class MojangVersionMetadata : JsonVersionMetadata
{
    private HttpClient _httpClient;
    private readonly string? _sha1;

    public string Url { get; }

    public MojangVersionMetadata(JsonVersionMetadataModel model, HttpClient httpClient) : base(model)
    {
        _httpClient = httpClient;
        IsSaved = false;

        if (string.IsNullOrEmpty(model.Url))
            throw new ArgumentNullException(nameof(model.Url));

        Url = model.Url;
        _sha1 = model.Sha1;
    }

    protected override async ValueTask<Stream> GetVersionJsonStream(CancellationToken cancellationToken)
    {
        var res = await _httpClient.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (string.IsNullOrEmpty(_sha1))
        {
            res.EnsureSuccessStatusCode();
            return await res.Content.ReadAsStreamAsync();
        }

        using (res)
        {
            res.EnsureSuccessStatusCode();
            using var source = await res.Content.ReadAsStreamAsync();
            var profile = new MemoryStream();
            await source.CopyToAsync(profile, StreamHelper.GetCopyBufferSize(source), cancellationToken);

            using var sha1 = SHA1.Create();
            profile.Position = 0;
            var digest = BitConverter.ToString(sha1.ComputeHash(profile)).Replace("-", "");
            if (!digest.Equals(_sha1, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"SHA-1 mismatch for version {Name}.");

            profile.Position = 0;
            return profile;
        }
    }
}