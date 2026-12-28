using CmlLib.Core.Utils;

namespace CmlLib.Core.Test;

public class ChangelogsTests
{
    private const string Article = """<article class="article">Fallback</article>""";
    private const string AlternateUrl =
        "https://feedback.minecraft.net/hc/en-us/articles/4415128577293-Minecraft-Java-Edition-1-18";

    [Theory]
    [InlineData("""{"entries":[]}""")]
    [InlineData("""{"entries":[{"version":"1.18"}]}""")]
    [InlineData("""{"entries":[{"version":"1.18","body":null}]}""")]
    public async Task MissingBodyUsesAlternateUrl(string feed)
    {
        var handler = new PatchNotesHandler(feed);
        using var client = new HttpClient(handler);
        var changelogs = await Changelogs.GetChangelogs(client);

        Assert.Equal(Article, await changelogs.GetChangelogHtml("1.18"));
        Assert.Equal(AlternateUrl, Assert.Single(handler.AlternateRequests));
    }

    [Fact]
    public async Task FeedBodyTakesPrecedence()
    {
        var handler = new PatchNotesHandler("""{"entries":[{"version":"1.18","body":"Feed"}]}""");
        using var client = new HttpClient(handler);
        var changelogs = await Changelogs.GetChangelogs(client);

        Assert.Equal("Feed", await changelogs.GetChangelogHtml("1.18"));
        Assert.Empty(handler.AlternateRequests);
    }

    private sealed class PatchNotesHandler(string feed) : HttpMessageHandler
    {
        public List<string> AlternateRequests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;
            var content = feed;
            if (url != "https://launchercontent.mojang.com/javaPatchNotes.json")
            {
                AlternateRequests.Add(url);
                content = Article;
            }

            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(content) });
        }
    }
}
