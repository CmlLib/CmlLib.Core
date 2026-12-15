using System.Collections;
using CmlLib.Core.VersionMetadata;
using Moq;

namespace CmlLib.Core.Test.VersionMetadata;

public class VersionMetadataEnumerationTests
{
    [Fact]
    public void non_generic_enumeration_returns_the_same_metadata_in_order()
    {
        var versions = new VersionMetadataCollection();
        versions.AddVersion(Mock.Of<IVersionMetadata>(v => v.Name == "second"));
        versions.AddVersion(Mock.Of<IVersionMetadata>(v => v.Name == "first"));

        var expected = versions.ToArray();
        var actual = new List<IVersionMetadata>();
        foreach (IVersionMetadata version in (IEnumerable)versions)
        {
            actual.Add(version);
        }

        Assert.Collection(actual,
            version => Assert.Same(expected[0], version),
            version => Assert.Same(expected[1], version));
    }
}
