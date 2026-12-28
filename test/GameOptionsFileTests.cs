using System.Globalization;
using System.Text;
using System.Text.Json;
using CmlLib.Core.Utils;

namespace CmlLib.Core.Test;

public class GameOptionsFileTests
{
    // Representative excerpts from the option formats used by each client generation.
    [Theory]
    [InlineData("music:1.0\r\nmouseSensitivity:0.500\r\nskin:Sample Pack.zip\r\nlastServer:\r\nkey_key.forward:17\r\n", Label = "1.0")]
    [InlineData("skin:Default\nmouseSensitivity:0.500\nlastServer:example.invalid:25565\nlang:en_US", Label = "1.6.4")]
    [InlineData("mouseSensitivity:0.500\r\nresourcePacks:[\"a,b.zip\",\"Sample Pack.zip\"]\r\nkey_key.forward:17", Label = "1.7.2")]
    [InlineData("renderClouds:fast\nmouseSensitivity:0.500\nincompatibleResourcePacks:[]\n", Label = "1.8.9")]
    [InlineData("version:1343\r\nmouseSensitivity:0.500\r\nlang:en_us\r\nkey_key.forward:17\r\n", Label = "1.12.2")]
    [InlineData("version:1519\nfullscreenResolution:1920x1080@60:24\nkey_key.forward:key.keyboard.w\nmouseSensitivity:0.500", Label = "1.13")]
    [InlineData("soundDevice:USB Audio\r\nmouseSensitivity:0.500\r\nlastServer:[2001:db8::1]:25565\r\n", Label = "1.18.2")]
    [InlineData("soundDevice:\"USB A\\u0026B \\\"DAC\\\"\"\nmouseSensitivity:0.500\nresourcePacks:[\"file/한 글.zip\"]\n", Label = "1.19")]
    [InlineData("cloudRange:32\nsoundDevice:\"\"\nmouseSensitivity:0.500\nsprintWindow:7\n", Label = "1.21.11")]
    [InlineData("preferredGraphicsBackend:\"auto\"\r\nmouseSensitivity:0.500\r\nweatherRadius:10\r\nlastServer:", Label = "26.4")]
    public void SavingChangesOnlyTheSelectedValueAcrossVanillaFormats(string original)
    {
        WithTempFile(path =>
        {
            File.WriteAllText(path, original);
            var expected = File.ReadAllLines(path);
            var file = GameOptionsFile.ReadFrom(path);
            Assert.Equal(0.5, file.GetValueAsDouble("mouseSensitivity"));

            file.SaveTo(path);
            Assert.Equal(expected, File.ReadAllLines(path));

            file.SetValue("mouseSensitivity", 0.75);
            file.SaveTo(path);

            expected[Array.IndexOf(expected, "mouseSensitivity:0.500")] = "mouseSensitivity:0.75";
            Assert.Equal(expected, File.ReadAllLines(path));
            Assert.Equal(0.75, GameOptionsFile.ReadFrom(path).GetValueAsDouble("mouseSensitivity"));
        });
    }

    [Fact]
    public void RemoveDeletesAllMatchingOptionsAndPreservesOtherLines()
    {
        WithTempFile(path =>
        {
            string[] lines = ["a:first", "b:1", "a", "", "A:other", "a:", "b:2"];
            File.WriteAllLines(path, lines);
            var file = GameOptionsFile.ReadFrom(path);

            Assert.True(file.Remove("a"));
            Assert.False(file.Remove("a"));
            file.SaveTo(path);

            Assert.False(GameOptionsFile.ReadFrom(path).ContainsKey("a"));
            Assert.Equal(new[] { "b:1", "a", "", "A:other", "b:2" }, File.ReadAllLines(path));
        });
    }

    [Fact]
    public void UpdatingAndAppendingPreserveUnrelatedLinesVerbatim()
    {
        WithTempFile(path =>
        {
            string[] original =
            [
                "lang:first",
                "mod.setting:  raw: value  ",
                "",
                "lang",
                "LANG:keep",
                "lang:en_us",
                "resourcePacks:[invalid json]",
                "soundDevice:\"USB A\\u0026B\"",
                "  spaced key  :  \"quoted value\"  ",
                "lastServer:"
            ];
            File.WriteAllLines(path, original);

            var file = GameOptionsFile.ReadFrom(path);
            file.SetRawValue("lang", "ko_kr");
            file.SetValue("fullscreen", true);
            file.SaveTo(path);

            var expected = original.ToList();
            expected[expected.IndexOf("lang:en_us")] = "lang:ko_kr";
            expected.Add("fullscreen:true");
            Assert.Equal(expected, File.ReadAllLines(path));
        });
    }

    [Fact]
    public void EditingLegacyOptionsPreservesTheSelectedEncoding()
    {
        WithTempFile(path =>
        {
            var encoding = CodePagesEncodingProvider.Instance.GetEncoding(949)!;
            File.WriteAllLines(path, ["skin:한글 Pack.zip", "guiScale:1"], encoding);

            var file = GameOptionsFile.ReadFrom(path, encoding);
            file.SetValue("guiScale", 2);
            file.SaveTo(path, encoding);

            Assert.Equal(new[] { "skin:한글 Pack.zip", "guiScale:2" }, File.ReadAllLines(path, encoding));
        });
    }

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
    public void SetRawValueRejectsNullWithoutAddingOrChangingEntries()
    {
        var file = new GameOptionsFile();
        file.SetRawValue("key", string.Empty);

        Assert.Throws<ArgumentNullException>("value", () => file.SetRawValue("key", null!));
        Assert.Throws<ArgumentNullException>("value", () => file.SetRawValue("other", null!));

        Assert.Single(file.Entries);
        Assert.Equal(string.Empty, file.GetRawString("key"));
    }

    [Fact]
    public void RawValuesAllowColonsAndLiteralBackslashSequences()
    {
        const string value = @"example.invalid:25565\r\n";
        var file = new GameOptionsFile();
        file.SetRawValue("lastServer", value);

        Assert.Equal(value, file.GetRawString("lastServer"));
    }

    [Theory]
    [InlineData("\r")]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void SetRawValueRejectsLineBreaksWithoutChangingEntries(string lineBreak)
    {
        var file = new GameOptionsFile();
        file.SetRawValue("lang", "en_us");
        var value = "ko_kr" + lineBreak + "fullscreen:true";

        Assert.Throws<ArgumentException>("value", () => file.SetRawValue("lang", value));
        Assert.Throws<ArgumentException>("value", () => file.SetRawValue("other", value));
        Assert.Single(file.Entries);
        Assert.Equal("en_us", file["lang"]);
    }

    [Theory]
    [InlineData("lang:extra")]
    [InlineData("lang\rextra")]
    [InlineData("lang\nextra")]
    public void SetRawValueRejectsSeparatorsInKeys(string key)
    {
        var file = new GameOptionsFile();

        Assert.Throws<ArgumentException>("key", () => file.SetRawValue(key, "value"));
        Assert.Empty(file.Entries);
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
    public void GetJsonStringDecodesEscapesWithoutChangingRawValue()
    {
        const string raw = "\"USB A\\u0026B \\\"DAC\\\"\"";
        var file = new GameOptionsFile();
        file.SetRawValue("soundDevice", raw);

        Assert.Equal("USB A&B \"DAC\"", file.GetJsonString("soundDevice"));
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
        Assert.Equal(value, file.GetJsonString("soundDevice"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("USB Audio")]
    public void GetJsonStringRejectsInvalidJson(string raw)
    {
        var file = new GameOptionsFile();
        file.SetRawValue("soundDevice", raw);

        Assert.ThrowsAny<JsonException>(() => file.GetJsonString("soundDevice"));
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
    public void DoubleValuesUseADecimalPointUnderACommaDecimalCulture()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var file = new GameOptionsFile();
            file.SetRawValue("gamma", "1.25");
            Assert.Equal(1.25, file.GetValueAsDouble("gamma"));

            file.SetRawValue("gamma", "1,25");
            Assert.Throws<FormatException>(() => file.GetValueAsDouble("gamma"));

            file.SetValue("gamma", 1.25);
            Assert.Equal("1.25", file.GetRawString("gamma"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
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
            Assert.False(file.ContainsKey("flag"));
            Assert.False(file.ContainsKey(""));
            Assert.Throws<KeyNotFoundException>(() => file.GetRawString("flag"));
            Assert.True(file.ContainsKey("empty"));
            Assert.Equal("", file.GetRawString("empty"));
            Assert.Equal("null", file.GetRawString("literal"));

            file.SetRawValue("key", "new");
            file.SaveTo(path);

            Assert.Equal(new[] { "flag", "", "empty:", "literal:null", "key:new" }, File.ReadAllLines(path));
        });
    }

    [Fact]
    public void GettersTreatLinesWithoutAColonAsMissingKeys()
    {
        WithTempFile(path =>
        {
            File.WriteAllText(path, "key");
            var file = GameOptionsFile.ReadFrom(path);

            Assert.Throws<KeyNotFoundException>(() => file["key"]);
            Assert.Throws<KeyNotFoundException>(() => file.GetJsonString("key"));
            Assert.Throws<KeyNotFoundException>(() => file.GetStringArray("key"));
            Assert.Throws<KeyNotFoundException>(() => file.GetValueAsInt("key"));
            Assert.Throws<KeyNotFoundException>(() => file.GetValueAsDouble("key"));
            Assert.Throws<KeyNotFoundException>(() => file.GetValueAsBool("key"));
        });
    }

    [Fact]
    public void UpdatesSkipLinesWithoutAColonAndAppendMissingOptions()
    {
        WithTempFile(path =>
        {
            File.WriteAllLines(path, ["key:1", "key:2", "key", "flag"]);
            var file = GameOptionsFile.ReadFrom(path);
            Assert.Equal(2, file.GetValueAsInt("key"));

            file.SetValue("key", 3);
            file.SetValue("flag", true);
            file.SaveTo(path);

            Assert.Equal(new[] { "key:1", "key:3", "key", "flag", "flag:true" }, File.ReadAllLines(path));
            var saved = GameOptionsFile.ReadFrom(path);
            Assert.Equal(3, saved.GetValueAsInt("key"));
            Assert.True(saved.GetValueAsBool("flag"));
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
