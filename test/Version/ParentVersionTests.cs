using CmlLib.Core.Version;

namespace CmlLib.Core.Test.Version;

public class ParentVersionTests
{
    [Fact]
    public void SelfReferenceThrowsBeforeYieldingTheSameVersionAgain()
    {
        var child = new MinecraftVersion("child");
        child.ParentVersion = child;

        using var versions = child.EnumerateToParent().GetEnumerator();
        Assert.True(versions.MoveNext());
        Assert.Same(child, versions.Current);
        Assert.Throws<VersionDependencyException>(() => versions.MoveNext());
    }

    [Fact]
    public void MissingPropertyThrowsBeforeRevisitingChild()
    {
        var child = new MinecraftVersion("child");
        child.ParentVersion = new MinecraftVersion("parent") { ParentVersion = child };

        var visits = 0;
        Assert.Throws<VersionDependencyException>(() => child.GetInheritedProperty(version =>
        {
            Assert.True(++visits <= 2);
            return version.JavaVersion;
        }));
        Assert.Equal(2, visits);
    }

    [Fact]
    public void DistinctEqualVersionsCanInheritProperties()
    {
        var child = new EqualVersion();
        child.ParentVersion = new EqualVersion { MainClass = "Example" };

        Assert.Equal("Example", child.GetInheritedProperty(version => version.MainClass));
        Assert.Null(child.GetInheritedProperty(version => version.JavaVersion));
    }

    private sealed class EqualVersion() : MinecraftVersion("same")
    {
        public override bool Equals(object? obj) => obj is EqualVersion;
        public override int GetHashCode() => 0;
    }
}
