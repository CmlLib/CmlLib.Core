using System.IO.Compression;
using CmlLib.Core.Files;
using CmlLib.Core.Natives;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;
using ICSharpCode.SharpZipLib.Zip;

namespace CmlLib.Core.Test.Natives;

public class NativeLibraryExtractorTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory();
    private readonly MinecraftPath path;
    private readonly string archive;
    private readonly string destination;
    private readonly MinecraftVersion version = new("test")
    {
        LibraryList = [
            new MLibrary("example:native:1")
            {
                Classifiers = new Dictionary<string, MFileMetadata>
                {
                    [LauncherOSRule.Linux] = new() { Path = "native.jar" }
                }
            }
        ]
    };

    public NativeLibraryExtractorTests()
    {
        path = new MinecraftPath(root.FullName);
        Directory.CreateDirectory(path.Library);
        archive = Path.Combine(path.Library, "native.jar");
        var directory = Directory.CreateDirectory(path.GetNativePath(version.Id));
        destination = Path.Combine(directory.FullName, "native.so");

        using var zip = System.IO.Compression.ZipFile.Open(archive, ZipArchiveMode.Create);
        using var entry = zip.CreateEntry("native.so", CompressionLevel.NoCompression).Open();
        entry.Write("payload"u8);
    }

    [Fact]
    public void ExtractReportsBlockedDestination()
    {
        Directory.CreateDirectory(destination);

        Assert.Throws<UnauthorizedAccessException>(() => Extract());
        Assert.True(Directory.Exists(destination));
    }

    [Fact]
    public void ExtractReportsLockedDestination()
    {
        using var locked = File.Create(destination);

        Assert.ThrowsAny<IOException>(() => Extract());
        Assert.True(File.Exists(destination));
    }

    [Fact]
    public void ExtractRemovesIncompleteFileOnChecksumFailure()
    {
        var bytes = File.ReadAllBytes(archive);
        var offset = bytes.AsSpan().IndexOf("payload"u8);
        Assert.True(offset >= 0);
        bytes[offset] ^= 1;
        File.WriteAllBytes(archive, bytes);

        Assert.Throws<ZipException>(() => Extract());
        Assert.False(File.Exists(destination));
    }

    [Fact]
    public void ExtractReplacesStaleFile()
    {
        File.WriteAllText(destination, "stale");

        Extract();

        Assert.Equal("payload", File.ReadAllText(destination));
    }

    private void Extract()
    {
        var context = new RulesEvaluatorContext(new LauncherOSRule(LauncherOSRule.Linux, LauncherOSRule.X64, ""));
        new NativeLibraryExtractor(new RulesEvaluator()).Extract(path, version, context);
    }

    public void Dispose() => root.Delete(true);
}
