using CmlLib.Core.Files;
using CmlLib.Core.Tasks;

namespace CmlLib.Core.Test.Tasks;

public class FileCopyTaskTests
{
    [Theory]
    [InlineData("OLD", null)]
    [InlineData("OLD", "3c01bdbb26f358bab27f267924aa2c9a03fcfdb8")]
    [InlineData("ABC", null)]
    [InlineData("ABC", "")]
    [InlineData("ABC", "3C01BDBB26F358BAB27F267924AA2C9A03FCFDB8")]
    public async Task ExecuteCopiesOnlyWhenEqualLengthContentDiffers(string initialContent, string? hash)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var source = Path.Combine(directory.FullName, "source");
            var destination = Path.Combine(directory.FullName, "destination");
            File.WriteAllText(source, "ABC");
            File.WriteAllText(destination, initialContent);
            var timestamp = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(destination, timestamp);
            var file = new GameFile("asset") { Path = source, Hash = hash };

            await new FileCopyTask(destination).Execute(file, default);

            Assert.Equal("ABC", File.ReadAllText(destination));
            if (initialContent == "ABC")
                Assert.Equal(timestamp, File.GetLastWriteTimeUtc(destination));
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
