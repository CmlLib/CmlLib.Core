using System.Text.Json.Serialization;

namespace CmlLib.Core.Rules;

public class LauncherOSVersionRange
{
    [JsonPropertyName("min")]
    public string? Min { get; set; }

    [JsonPropertyName("max")]
    public string? Max { get; set; }

    internal bool Contains(string? version)
    {
        if (Min == null && Max == null)
            return true;

        if (!System.Version.TryParse(version, out var current))
            return false;

        if (Min != null && (!System.Version.TryParse(Min, out var min) || current < min))
            return false;

        return Max == null || (System.Version.TryParse(Max, out var max) && current < max);
    }
}
