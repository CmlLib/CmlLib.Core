using System.Diagnostics;
using CmlLib.Core.CommandParser;

namespace CmlLib.Core.Test.CommandParser;

public class ProcessArgumentTests
{
    [Theory]
    [InlineData(@"C:\Game Files\", "\"C:\\Game Files\\\\\"")]
    [InlineData(@"C:\Game Files\\", "\"C:\\Game Files\\\\\\\\\"")]
    [InlineData(@"C:\Game\", @"C:\Game\")]
    [InlineData("a\\\"b", "a\\\\\\\"b")]
    [InlineData("a b\\\"c", "\"a b\\\\\\\"c\"")]
    public async Task preserves_argument_boundaries(string input, string escaped)
    {
        var builder = new CommandLineBuilder();
        builder.AddArguments([input, "--uuid", "abc"]);
        Assert.Equal(escaped + " --uuid abc", builder.Build());

        if (!File.Exists("/usr/bin/printf"))
            return;

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = "/usr/bin/printf",
            Arguments = @"%s\n " + builder.Build(),
            UseShellExecute = false,
            RedirectStandardOutput = true
        })!;
        var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0, process.ExitCode);
        Assert.Equal(input + "\n--uuid\nabc\n", output);
    }
}
