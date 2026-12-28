using CmlLib.Core.VersionMetadata;
using Moq;

namespace CmlLib.Core.Test.VersionMetadata;

public class VersionMetadataSorterTests
{
    [Theory]
    [InlineData(MVersionNullReleaseDateSortOption.AsLatest, true, 1)]
    [InlineData(MVersionNullReleaseDateSortOption.AsLatest, false, 0)]
    [InlineData(MVersionNullReleaseDateSortOption.AsOldest, true, 0)]
    [InlineData(MVersionNullReleaseDateSortOption.AsOldest, false, 1)]
    public void sort_missing_release_date(
        MVersionNullReleaseDateSortOption missingDate,
        bool ascending,
        int expectedIndex)
    {
        var undated = Mock.Of<IVersionMetadata>(v =>
            v.Type == "release" && v.Name == "a" && v.ReleaseTime == DateTimeOffset.MinValue);
        var dated = Mock.Of<IVersionMetadata>(v =>
            v.Type == "release" && v.Name == "b" && v.ReleaseTime == DateTimeOffset.UnixEpoch);
        var sorter = new VersionMetadataSorter(new MVersionSortOption
        {
            PropertyOrderBy = MVersionSortPropertyOption.ReleaseDate,
            NullReleaseDateSortOption = missingDate,
            AscendingPropertyOrder = ascending
        });

        var sorted = sorter.Sort([undated, dated]);

        Assert.Same(undated, sorted[expectedIndex]);
    }
}
