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

    private static IVersion Parse(string json) =>
        JsonVersionParser.ParseFromJsonString(json, new JsonVersionParserOptions());

    private static IEnumerable<string> Values(IVersion version) =>
        version.ConcatInheritedGameArguments().SelectMany(arg => arg.Values);
}
