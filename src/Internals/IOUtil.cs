using CmlLib.Core.Utils;

namespace CmlLib.Core.Internals;

internal static class IOUtil
{
    public static void CreateParentDirectory(string filePath)
    {
        var dirPath = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dirPath))
            Directory.CreateDirectory(dirPath);
    }

    public static string NormalizePath(string path)
    {
        return Path.GetFullPath(path)
            .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
            .TrimEnd(Path.DirectorySeparatorChar);
    }

    public static string CombinePath(IEnumerable<string> paths, string pathSeparator)
    {
        return string.Join(pathSeparator, paths.Select(Path.GetFullPath));
    }

    public static bool CheckFileValidation(string path, string? compareHash)
    {
        if (!File.Exists(path))
            return false;
        
        var fileHash = HashUtil.ComputeFileSHA1(path);
        return fileHash == compareHash;
    }
}
