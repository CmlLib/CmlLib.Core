using System.Text.Json;
using CmlLib.Core.FileExtractors;
using CmlLib.Core.Rules;
using CmlLib.Core.Test.Version;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.FileExtractors;

public class NativeClassifierTests
{
    [Fact]
    public void WindowsArm64ReportsUnsupportedTwitchClassifier()
    {
        using var json = JsonDocument.Parse(JsonLibraryParserTests.native_library_with_arch);
        var library = JsonLibraryParser.Parse(json.RootElement)!;
        var context = new RulesEvaluatorContext(new LauncherOSRule(LauncherOSRule.Windows, LauncherOSRule.Arm64, ""));
        var files = LibraryFileExtractor.Extractor.ExtractTasks(
            "https://libraryserver", new MinecraftPath(), library, context);

        var error = Assert.Throws<NotSupportedException>(() => files.ToArray());
        Assert.Contains(library.Name, error.Message);
        Assert.Contains("natives-windows-arm64", error.Message);
    }
}
