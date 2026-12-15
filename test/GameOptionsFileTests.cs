using CmlLib.Core.Utils;

namespace CmlLib.Core.Test;

public class GameOptionsFileTests
{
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
