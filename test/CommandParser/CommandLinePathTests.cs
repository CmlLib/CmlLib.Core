using CmlLib.Core.ProcessBuilder;

namespace CmlLib.Core.Test.CommandParser;

public class CommandLinePathTests
{
    [Theory]
    [InlineData(@"-Dfoo=""C:\Program Files\Java""", @"-Dfoo=C:\Program Files\Java")]
    [InlineData(@"C:\Java\bin", @"C:\Java\bin")]
    [InlineData(@"\\server\share\", @"\\server\share\")]
    [InlineData("-Dfoo=\"a\\\"b\"", "-Dfoo=a\"b")]
    public void ParseSingleArgument(string command, string expected)
    {
        Assert.Equal(expected, Assert.Single(MArgument.FromCommandLine(command).Values));
    }

    [Fact]
    public void TrailingSeparatorPreservesArgumentBoundary()
    {
        var argument = MArgument.FromCommandLine(@"C:\Java\ -version");

        Assert.Equal([@"C:\Java\", "-version"], argument.Values);
    }
}
