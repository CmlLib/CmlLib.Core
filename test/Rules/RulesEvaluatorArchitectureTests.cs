using CmlLib.Core.Rules;

namespace CmlLib.Core.Test.Rules;

public class RulesEvaluatorArchitectureTests
{
    [Theory]
    [InlineData(LauncherOSRule.X86, LauncherOSRule.X86, true)]
    [InlineData(LauncherOSRule.X64, LauncherOSRule.X64, true)]
    [InlineData(LauncherOSRule.X86, "x86", true)]
    [InlineData(LauncherOSRule.X64, "x64", true)]
    [InlineData("x86", LauncherOSRule.X86, true)]
    [InlineData("x64", LauncherOSRule.X64, true)]
    [InlineData(LauncherOSRule.X86, LauncherOSRule.X64, false)]
    [InlineData(LauncherOSRule.X64, LauncherOSRule.X86, false)]
    public void Match_compares_architecture_constants_and_aliases(
        string ruleArch, string contextArch, bool expected)
    {
        var rule = new LauncherRule
        {
            Action = "allow",
            OS = new LauncherOSRule(LauncherOSRule.Windows, ruleArch, "")
        };
        var context = new RulesEvaluatorContext(
            new LauncherOSRule(LauncherOSRule.Windows, contextArch, ""));

        Assert.Equal(expected, new RulesEvaluator().Match([rule], context));
    }
}
