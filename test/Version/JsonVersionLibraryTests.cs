using System.Text.Json;
using CmlLib.Core.Version;

namespace CmlLib.Core.Test.Version;

public class JsonVersionLibraryTests
{
    private const string Json = """
        {
            "id": "test",
            "libraries": [
                {"name":"g:a:1"},
                {"name":"g:b:1","clientreq":"yes"},
                {"name":"g:c:1"},
                {"name":"g:d:1","natives":false},
                {"name":"g:e:1"}
            ]
        }
        """;

    [Fact]
    public void keeps_valid_libraries_in_order_by_default()
    {
        using var version = new JsonVersion(JsonDocument.Parse(Json), new JsonVersionParserOptions());

        Assert.Equal(["g:a:1", "g:c:1", "g:e:1"], version.Libraries.Select(lib => lib.Name));
    }

    [Fact]
    public void strict_mode_throws_on_invalid_client_requirement()
    {
        var options = new JsonVersionParserOptions { SkipError = false };
        using var version = new JsonVersion(JsonDocument.Parse(Json), options);

        Assert.Throws<InvalidOperationException>(() => version.Libraries);
    }
}
