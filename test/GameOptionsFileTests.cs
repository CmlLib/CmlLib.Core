using CmlLib.Core.Utils;

namespace CmlLib.Core.Test;

public class GameOptionsFileTests
{
    [Theory]
    [InlineData("key", "key", null)]
    [InlineData("key:", "key", "")]
    [InlineData("key:first:second", "key", "first:second")]
    [InlineData(":value", "", "value")]
    public void ReadFileSplitsOnlyAtFirstColon(string line, string key, string? value)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, line);

            var entry = Assert.Single(GameOptionsFile.ReadFile(path).Entries);

            Assert.Equal(key, entry.Key);
            Assert.Equal(value, entry.Value);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SaveToAnotherPathPreservesEntryOrderAndLeavesSourceUnchanged()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var source = Path.Combine(directory.FullName, "source.txt");
            var destination = Path.Combine(directory.FullName, "destination.txt");
            string[] lines = ["key:first", "", "key:last"];
            File.WriteAllLines(source, lines);

            var file = GameOptionsFile.ReadFile(source);
            var entries = file.Entries;
            file.SetRawValue("key", "updated");
            file.Save(destination);

            Assert.Equal("first", entries[0].Value);
            Assert.Null(entries[1].Value);
            Assert.Equal("updated", entries[2].Value);
            Assert.Equal(lines, File.ReadAllLines(source));
            Assert.Equal(new[] { "key:first", "", "key:updated" }, File.ReadAllLines(destination));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
