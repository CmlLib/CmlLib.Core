using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ModLoaders.QuiltMC;

namespace CmlLib.Core.Test;

public class LoaderResponseTests
{
    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("42")]
    public async Task NonArrayResponsesYieldNoLoaders(string json)
    {
        using var client = new HttpClient(new ResponseHandler(json));
        var fabric = new FabricInstaller(client);
        var quilt = new QuiltInstaller(client);

        Assert.Empty(await fabric.GetLoaders("1.20"));
        Assert.Null(await fabric.GetFirstLoader("1.20"));
        Assert.Empty(await quilt.GetLoaders("1.20"));
        Assert.Null(await quilt.GetFirstLoader("1.20"));
    }

    private sealed class ResponseHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage
            {
                Content = new StringContent(json)
            });
        }
    }
}
