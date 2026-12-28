using CmlLib.Core.Version;

namespace CmlLib.Core.Test.Version;

public class LegacyGameArgumentsTests
{
    [Fact]
    public void QuotedTitleAndRepeatedSpacesProduceThreeArguments()
    {
        const string json = """
            {"id":"legacy","minecraftArguments":"--title \"Test World\"  --demo"}
            """;
        var version = JsonVersionParser.ParseFromJsonString(json, new JsonVersionParserOptions());

        var values = version.GetGameArguments(false).Select(arg => Assert.Single(arg.Values));

        Assert.Equal(["--title", "Test World", "--demo"], values);
    }

    [Fact]
    public void WindowsPathRetainsSeparatorsBeforeQuotedTitleAndFlag()
    {
        const string json = """
            {"id":"legacy","minecraftArguments":"--dir C:\\Games\\World --title \"Test World\" --demo"}
            """;
        var version = JsonVersionParser.ParseFromJsonString(json, new JsonVersionParserOptions());

        var values = version.GetGameArguments(false).Select(arg => Assert.Single(arg.Values));

        Assert.Equal(["--dir", @"C:\Games\World", "--title", "Test World", "--demo"], values);
    }
}
