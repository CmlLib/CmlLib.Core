namespace CmlLib.Core.Internals;

internal static class Extensions
{
    // .NET Standard 2.0 has no instance overload that accepts a cancellation token.
    public static Task<Stream> ReadAsStreamAsync(this HttpContent content, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return content.ReadAsStreamAsync();
    }
}
