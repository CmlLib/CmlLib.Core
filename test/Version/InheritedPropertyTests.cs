using CmlLib.Core.Version;

namespace CmlLib.Core.Test.Version;

public class InheritedPropertyTests
{
    [Theory]
    [InlineData(null, "example.Main")]
    [InlineData("", "example.Main")]
    [InlineData("example.Child", "example.Child")]
    public void resolves_main_class(string? mainClass, string expected)
    {
        var child = new MinecraftVersion("child")
        {
            MainClass = mainClass,
            ParentVersion = new MinecraftVersion("parent") { MainClass = "example.Main" }
        };

        Assert.Equal(expected, child.GetInheritedProperty(v => v.MainClass));
    }

    [Fact]
    public void preserves_non_string_values()
    {
        var child = new MinecraftVersion("child")
        {
            ReleaseTime = DateTimeOffset.UnixEpoch,
            ParentVersion = new MinecraftVersion("parent")
        };

        Assert.Equal(DateTimeOffset.UnixEpoch, child.GetInheritedProperty(v => v.ReleaseTime));
    }
}
