using System.Text;
using System.Text.Json;
using CmlLib.Core.Utils;

namespace CmlLib.Core.Test;

public class GameOptionsFileTests
{
    [Fact]
    public void RawStringsPreserveWhitespaceAndQuotesAsUtf8WithoutBom()
    {
        const string value = "  한글 \"Pack\"  ";
        var path = Path.GetTempFileName();
        try
        {
            var file = new GameOptionsFile();
            file.SetRawValue("skin", value);
            file.SaveTo(path);

            var expected = Encoding.UTF8.GetBytes($"skin:{value}{Environment.NewLine}");
            Assert.Equal(expected, File.ReadAllBytes(path));
            Assert.Equal(value, GameOptionsFile.ReadFrom(path).GetRawValue("skin"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void GetValueAsJsonStringDecodesEscapesWithoutChangingRawValue()
    {
        const string raw = "\"USB A\\u0026B \\\"DAC\\\"\"";
        var file = new GameOptionsFile();
        file.SetRawValue("soundDevice", raw);

        Assert.Equal("USB A&B \"DAC\"", file.GetValueAsJsonString("soundDevice"));
        Assert.Equal(raw, file.GetRawValue("soundDevice"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Headphones")]
    [InlineData("  USB A&B \"DAC\"\\한글\n  ")]
    public void SetJsonStringAlwaysWritesAJsonString(string value)
    {
        var file = new GameOptionsFile();
        file.SetJsonString("soundDevice", value);

        Assert.StartsWith("\"", file.GetRawValue("soundDevice"));
        Assert.Equal(value, file.GetValueAsJsonString("soundDevice"));
    }

    [Fact]
    public void GetValueAsJsonStringRejectsUnquotedText()
    {
        var file = new GameOptionsFile();
        file.SetRawValue("soundDevice", "USB Audio");

        Assert.ThrowsAny<JsonException>(() => file.GetValueAsJsonString("soundDevice"));
    }

    [Theory]
    [InlineData("key", "key", null)]
    [InlineData("key:", "key", "")]
    [InlineData("key:first:second", "key", "first:second")]
    [InlineData(":value", "", "value")]
    public void ReadFromSplitsOnlyAtFirstColon(string line, string key, string? value)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, line);

            var entry = Assert.Single(GameOptionsFile.ReadFrom(path).Entries);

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

            var file = GameOptionsFile.ReadFrom(source);
            var entries = file.Entries;
            file.SetRawValue("key", "updated");
            file.SaveTo(destination);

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
