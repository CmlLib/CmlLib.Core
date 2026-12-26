using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test;

public class QuickPlayAddressTests
{
    [Theory]
    [InlineData("2001:db8::1", 25566, "[2001:db8::1]:25566")]
    [InlineData("[2001:db8::1]", 25566, "[2001:db8::1]:25566")]
    [InlineData("play.example.org", 25566, "play.example.org:25566")]
    [InlineData("192.0.2.1", 25566, "192.0.2.1:25566")]
    [InlineData("2001:db8::1", 25565, "2001:db8::1")]
    public void BuildsQuickPlayEndpoint(string host, int port, string expected)
    {
        var option = new MLaunchOption
        {
            JavaPath = "java",
            Path = new MinecraftPath("."),
            StartVersion = new MinecraftVersion("26.4")
            {
                GameArguments = [new MArgument(["--quickPlayMultiplayer", "${quickPlayMultiplayer}"])]
            },
            ServerIp = host,
            ServerPort = port
        };
        var builder = new MinecraftProcessBuilder(
            new RulesEvaluator(), new RulesEvaluatorContext(LauncherOSRule.Current), option);

        Assert.EndsWith("--quickPlayMultiplayer " + expected, builder.BuildArguments());
    }
}
