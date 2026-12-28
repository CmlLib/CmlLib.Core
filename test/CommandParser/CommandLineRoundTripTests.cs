using CmlLib.Core.CommandParser;

namespace CmlLib.Core.Test.CommandParser;

public class CommandLineRoundTripTests
{
    [Theory]
    [InlineData(@"C:\My Games\")]
    [InlineData(@"C:\My Games\\")]
    [InlineData(@"C:\Games\")]
    [InlineData("a\\\"b")]
    [InlineData("a b\\\\\"c")]
    public void AddArgumentsPreservesBackslashesAndFollowingFlag(string value)
    {
        string[] args = ["--dir", value, "--demo"];
        var builder = new CommandLineBuilder();
        builder.AddArguments(args);

        Assert.Equal(args, Parser.ParseCommandLineToArguments(builder.Build()));
    }

    [Theory]
    [InlineData("Test World")]
    [InlineData("")]
    [InlineData("a\"b")]
    public void KeylessArgumentRoundTripsAsOneValue(string value)
    {
        var builder = new CommandLineBuilder();
        builder.AddKeyValueArgument(KeyValueArgument.Create("", value));
        builder.AddArguments(["--demo"]);

        Assert.Equal([value, "--demo"], Parser.ParseCommandLineToArguments(builder.Build()));
    }
}
