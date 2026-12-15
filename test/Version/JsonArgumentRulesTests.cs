using System.Text.Json;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.Version;

public class JsonArgumentRulesTests
{
    [Fact]
    public void command_respects_object_and_array_rules_before_compatibility_rules()
    {
        using var document = JsonDocument.Parse("""
            [
                {"rules":{"action":"disallow"},"value":"-Xmx1G"},
                {"rules":[{"action":"disallow"}],"value":"-Xms1G"},
                {"rules":{"action":"allow"},"compatibilityRules":[{"action":"disallow"}],"value":"--demo"},
                {"compatibilityRules":[{"action":"disallow"}],"value":"--fullscreen"}
            ]
            """);
        var builder = new MinecraftArgumentBuilder(
            new RulesEvaluator(),
            new RulesEvaluatorContext(LauncherOSRule.Current),
            new Dictionary<string, string?>());

        builder.AddArguments(JsonArgumentParser.Parse(document.RootElement));

        Assert.Equal("--demo", builder.Build());
    }
}
