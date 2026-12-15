using System.Text;
using System.Text.Json;
using CmlLib.Core.Utils;

namespace CmlLib.Core.Test;

public class GameOptionsFileTests
{
    [Fact]
    public void ReadFromAppliesTheByteLimitWithDefaultAndExplicitEncodings()
    {
        WithTempFile(path =>
        {
            var bytes = Encoding.UTF8.GetBytes("key:한글");
            File.WriteAllBytes(path, bytes);

            var file = GameOptionsFile.ReadFrom(path, maxOptionFileLength: bytes.Length);
            Assert.Equal("한글", file["key"]);
            Assert.Throws<IOException>(() => GameOptionsFile.ReadFrom(path, bytes.Length - 1));
            Assert.Throws<IOException>(() => GameOptionsFile.ReadFrom(path, Encoding.UTF8, bytes.Length - 1));
        });
    }

    [Fact]
    public void ReadFromRejectsNegativeByteLimits()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            GameOptionsFile.ReadFrom("options.txt", maxOptionFileLength: -1));
    }

    [Fact]
    public void RawStringsPreserveWhitespaceAndQuotesAsUtf8WithoutBom()
    {
        const string value = "  한글 \"Pack\"  ";
        WithTempFile(path =>
        {
            var file = new GameOptionsFile();
            file.SetRawValue("skin", value);
            file.SaveTo(path);

            var expected = Encoding.UTF8.GetBytes($"skin:{value}{Environment.NewLine}");
            Assert.Equal(expected, File.ReadAllBytes(path));
            Assert.Equal(value, GameOptionsFile.ReadFrom(path).GetRawString("skin"));
        });
    }

    [Fact]
    public void GetStringAsJsonStringDecodesEscapesWithoutChangingRawValue()
    {
        const string raw = "\"USB A\\u0026B \\\"DAC\\\"\"";
        var file = new GameOptionsFile();
        file.SetRawValue("soundDevice", raw);

        Assert.Equal("USB A&B \"DAC\"", file.GetStringAsJsonString("soundDevice"));
        Assert.Equal(raw, file.GetRawString("soundDevice"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Headphones")]
    [InlineData("  USB A&B \"DAC\"\\한글\n  ")]
    public void SetJsonStringAlwaysWritesAJsonString(string value)
    {
        var file = new GameOptionsFile();
        file.SetJsonString("soundDevice", value);

        Assert.StartsWith("\"", file.GetRawString("soundDevice"));
        Assert.Equal(value, file.GetStringAsJsonString("soundDevice"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("USB Audio")]
    public void GetStringAsJsonStringRejectsInvalidJson(string raw)
    {
        var file = new GameOptionsFile();
        file.SetRawValue("soundDevice", raw);

        Assert.ThrowsAny<JsonException>(() => file.GetStringAsJsonString("soundDevice"));
    }

    [Fact]
    public void GetStringArrayPreservesCommasQuotesAndBackslashes()
    {
        var file = new GameOptionsFile();
        string[] packs = ["file/a,b.zip", "file/\"quoted\".zip", "file/a\\b.zip"];
        file.SetValue("resourcePacks", packs);

        Assert.Equal(packs, file.GetStringArray("resourcePacks"));
    }

    [Fact]
    public void ScalarGettersParseTextUsingDotNetRules()
    {
        var file = new GameOptionsFile();
        file.SetRawValue("integer", " +42 ");
        file.SetRawValue("number", "1.25e2");
        file.SetRawValue("boolean", "True");

        Assert.Equal(42, file.GetValueAsInt("integer"));
        Assert.Equal(125d, file.GetValueAsDouble("number"));
        Assert.True(file.GetValueAsBool("boolean"));
    }

    [Theory]
    [InlineData("1.9")]
    [InlineData("1e2")]
    public void GetValueAsIntRejectsNonIntegerFormats(string raw)
    {
        var file = new GameOptionsFile();
        file.SetRawValue("key", raw);

        Assert.Throws<FormatException>(() => file.GetValueAsInt("key"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public void ScalarGettersRejectEmptyAndLiteralNullValues(string raw)
    {
        var file = new GameOptionsFile();
        file.SetRawValue("key", raw);

        Assert.Throws<FormatException>(() => file.GetValueAsInt("key"));
        Assert.Throws<FormatException>(() => file.GetValueAsDouble("key"));
        Assert.Throws<FormatException>(() => file.GetValueAsBool("key"));
    }

    [Theory]
    [InlineData("key", "key", null)]
    [InlineData("key:", "key", "")]
    [InlineData("key:first:second", "key", "first:second")]
    [InlineData(":value", "", "value")]
    public void ReadFromSplitsOnlyAtFirstColon(string line, string key, string? value)
    {
        WithTempFile(path =>
        {
            File.WriteAllText(path, line);

            var entry = Assert.Single(GameOptionsFile.ReadFrom(path).Entries);

            Assert.Equal(key, entry.Key);
            Assert.Equal(value, entry.Value);
        });
    }

    [Fact]
    public void SavingAnEditPreservesMissingEmptyAndLiteralNullValues()
    {
        WithTempFile(path =>
        {
            string[] lines = ["flag", "", "empty:", "literal:null", "key:old"];
            File.WriteAllLines(path, lines);

            var file = GameOptionsFile.ReadFrom(path);
            Assert.Null(file.GetRawString("flag"));
            Assert.Equal("", file.GetRawString("empty"));
            Assert.Equal("null", file.GetRawString("literal"));

            file.SetRawValue("key", "new");
            file.SaveTo(path);

            Assert.Equal(new[] { "flag", "", "empty:", "literal:null", "key:new" }, File.ReadAllLines(path));
        });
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

    private static void WithTempFile(Action<string> test)
    {
        var path = Path.GetTempFileName();
        try
        {
            test(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
