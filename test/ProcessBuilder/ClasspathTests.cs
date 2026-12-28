using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Rules;

namespace CmlLib.Core.Test;

public class ClasspathTests
{
    [Theory]
    [InlineData("-cp extra.jar", "-cp extra.jar")]
    [InlineData("-classpath extra.jar", "-classpath extra.jar")]
    [InlineData("--class-path extra.jar", "--class-path extra.jar")]
    [InlineData("-ea", "-ea -cp generated.jar")]
    public void TryAddClassPath_adds_default_only_when_missing(string input, string expected)
    {
        var builder = new MinecraftArgumentBuilder(
            new RulesEvaluator(),
            new RulesEvaluatorContext(new LauncherOSRule()),
            new Dictionary<string, string?> { ["classpath"] = "generated.jar" });
        builder.AddArguments([MArgument.FromCommandLine(input)]);

        builder.TryAddClassPath();

        Assert.Equal(expected, builder.Build());
    }
}
