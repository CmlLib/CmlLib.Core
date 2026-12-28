using CmlLib.Core.Version;

namespace CmlLib.Core.Test.Version;

public class InheritedLegacyArgumentsTests
{
    [Theory]
    [InlineData("""{"id":"child","inheritsFrom":"parent"}""", "parent")]
    [InlineData("""{"id":"child","inheritsFrom":"parent","minecraftArguments":"--name child"}""", "child")]
    public void UsesClosestLegacyTemplateOnce(string json, string expectedName)
    {
        var parent = Parse("""{"id":"parent","minecraftArguments":"--name parent"}""");
        var child = Parse(json);
        child.ParentVersion = parent;

        Assert.Equal(["--name", expectedName], Values(child));
    }

    [Fact]
    public void KeepsModernAdditionsAfterNearestLegacyTemplate()
    {
        var root = Parse("""{"id":"root","minecraftArguments":"--old"}""");
        var parent = Parse("""{"id":"parent","minecraftArguments":"--name parent"}""");
        var child = Parse("""{"id":"child","arguments":{"game":["--extra"]}}""");
        parent.ParentVersion = root;
        child.ParentVersion = parent;

        Assert.Equal(["--name", "parent", "--extra"], Values(child));
    }

    [Theory]
    [InlineData("""{"id":"child","minecraftArguments":"--child","arguments":{}}""", "--child")]
    [InlineData("""{"id":"child","minecraftArguments":"--child","arguments":null}""", "--parent")]
    [InlineData("""{"id":"child","minecraftArguments":"--child","arguments":{"game":null}}""", "--parent")]
    public void OnlyMissingGameListsAllowLegacyFallback(string json, string expected)
    {
        var child = Parse(json);
        child.ParentVersion = Parse("""{"id":"parent","minecraftArguments":"--parent"}""");

        Assert.Equal([expected], Values(child));
    }

    [Fact]
    public void StrictParsingRejectsMalformedArguments()
    {
        var child = JsonVersionParser.ParseFromJsonString(
            """{"id":"child","minecraftArguments":"--child","arguments":null}""",
            new JsonVersionParserOptions { SkipError = false });

        Assert.Throws<InvalidOperationException>(() => Values(child).ToArray());
    }

    private static IVersion Parse(string json) =>
        JsonVersionParser.ParseFromJsonString(json, new JsonVersionParserOptions());

    private static IEnumerable<string> Values(IVersion version) =>
        version.ConcatInheritedGameArguments().SelectMany(arg => arg.Values);
}
