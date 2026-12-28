using System.Security.Cryptography;
using System.Text;

namespace CmlLib.Core.Utils;

public static class HashUtil
{
    public static string ComputeSHA256Hex(string value)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(value));
        return toUpperHex(hash);
    }

    public static string ComputeFileSHA1(string path)
    {
        using var file = File.OpenRead(path);
        using var sha1 = SHA1.Create();
        var hash = sha1.ComputeHash(file);
        return toUpperHex(hash).ToLowerInvariant();
    }

    private static string toUpperHex(byte[] hash) =>
        BitConverter.ToString(hash).Replace("-", "");
}
