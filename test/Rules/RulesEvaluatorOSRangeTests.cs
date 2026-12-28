using System.Text.Json;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.Rules;

public class RulesEvaluatorOSRangeTests
{
    [Theory]
    [InlineData("10.0.10240", "-XX:+UseG1GC")]
    [InlineData("10.0.17133.999", "-XX:+UseG1GC")]
    [InlineData("10.0.17134", "-XX:+UseZGC")]
    [InlineData("10.0.22000", "-XX:+UseZGC")]
    [InlineData("6.3.9600", "-XX:+UseG1GC")]
    public void Windows_selects_one_collector_from_26_2_defaults(string version, string expected)
    {
        using var defaults = JsonDocument.Parse("""
            [
              {
                "rules": [
                  { "action": "allow", "os": { "name": "osx" } },
                  { "action": "allow", "os": { "name": "linux" } },
                  { "action": "allow", "os": { "name": "windows", "versionRange": { "min": "10.0.17134" } } }
                ],
                "value": ["-XX:+UseZGC"]
              },
              {
                "rules": [
                  { "action": "allow", "os": { "name": "windows", "versionRange": { "max": "10.0.17134" } } }
                ],
                "value": ["-XX:+UseG1GC"]
              }
            ]
            """);
        var context = new RulesEvaluatorContext(
            new LauncherOSRule(LauncherOSRule.Windows, LauncherOSRule.X64, version));
        var evaluator = new RulesEvaluator();
        var collectors = JsonArgumentParser.Parse(defaults.RootElement)
            .Where(arg => evaluator.Match(arg.Rules, context))
            .SelectMany(arg => arg.Values);

        Assert.Equal(expected, Assert.Single(collectors));
    }

    [Theory]
    [InlineData("10.0.99", "10.0.9", "10.0.100", true)]
    [InlineData("10.0.100", "10.0.9", "10.0.100", false)]
    [InlineData("11.0", "10.0", "12.0", false)]
    [InlineData("", "10.0", "12.0", false)]
    [InlineData("", null, null, true)]
    [InlineData("10.0", "invalid", "12.0", false)]
    [InlineData("10.0", "9.0", "invalid", false)]
    public void Range_and_version_pattern_must_both_match(
        string version, string? min, string? max, bool expected)
    {
        var rule = new LauncherRule
        {
            Action = "allow",
            OS = new LauncherOSRule
            {
                Version = @"^10\.",
                VersionRange = new LauncherOSVersionRange { Min = min, Max = max }
            }
        };
        var context = new RulesEvaluatorContext(new LauncherOSRule { Version = version });

        Assert.Equal(expected, new RulesEvaluator().Match([rule], context));
    }
}
