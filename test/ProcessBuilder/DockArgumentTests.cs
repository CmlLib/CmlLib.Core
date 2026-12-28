using CmlLib.Core.CommandParser;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Rules;

namespace CmlLib.Core.Test;

public class DockArgumentTests
{
    [Theory]
    [InlineData("MyGame", "/icons/game.icns")]
    [InlineData("My Game", "/Game Icons/My Game.icns")]
    public void DockOptionsKeepEachValueInOneArgument(string name, string icon)
    {
        var builder = new MinecraftArgumentBuilder(
            new RulesEvaluator(),
            new RulesEvaluatorContext(new LauncherOSRule { Name = LauncherOSRule.OSX }),
            new Dictionary<string, string?>());

        builder.TryAddDockName(name);
        builder.TryAddDockIcon(icon);
        builder.TryAddDockName("Fallback");
        builder.TryAddDockIcon("fallback.icns");
        builder.AddArguments(["example.Main"]);

        var arguments = Parser.ParseCommandLineToArguments(builder.Build());
        Assert.Equal(new[] { $"-Xdock:name={name}", $"-Xdock:icon={icon}", "example.Main" }, arguments);
    }
}
