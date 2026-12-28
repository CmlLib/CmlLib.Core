using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Java;
using CmlLib.Core.Rules;
using CmlLib.Core.Tasks;

namespace CmlLib.Core.Test.FileExtractors;

public class LegacyJavaExtractionTests
{
    // LZMA-compressed ZIP containing "ok" in bin/sample.
    private static readonly byte[] Archive = Convert.FromBase64String(
        "XQAAgAD//////////wAoErxgKJfVaKBX4swFgdBPDqWaPgPKq9t3XWXNd3aJSlW0AAiJ1Qyc14vwpISx8aGw4O6ZwhcmR6YgfJ3hyBIeWNbwnVf//ZeuQA==");

    [Theory]
    [InlineData(4)]
    [InlineData(12)]
    public async Task IncompleteHeaderReleasesCallerArchiveForRetry(int length)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.FullName, "input.lzma");
            var task = new LegacyJavaExtractionTask(root.FullName);
            var file = new GameFile("input") { Path = path, UpdateTask = [task] };
            var token = TestContext.Current.CancellationToken;
            File.WriteAllBytes(path, Archive[..length]);

            await Assert.ThrowsAsync<InvalidDataException>(() => file.ExecuteUpdateTask(token).AsTask());
            Assert.True(File.Exists(path));
            using (var stream = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.None))
                stream.Write(Archive);

            await file.ExecuteUpdateTask(token);
            Assert.Equal("ok", File.ReadAllText(Path.Combine(root.FullName, "bin", "sample")));
            using var reopened = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public async Task AlternateInputPreservesBothArchives()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var plannedPath = Path.Combine(root.FullName, "planned.lzma");
            var inputPath = Path.Combine(root.FullName, "input.lzma");
            File.WriteAllBytes(plannedPath, Archive[..4]);
            File.WriteAllBytes(inputPath, Archive);
            var task = new LegacyJavaExtractionTask(root.FullName, plannedPath);
            var file = new GameFile("input") { Path = inputPath };

            await task.Execute(file, TestContext.Current.CancellationToken);

            Assert.Equal("ok", File.ReadAllText(Path.Combine(root.FullName, "bin", "sample")));
            Assert.Equal(Archive[..4], File.ReadAllBytes(plannedPath));
            Assert.Equal(Archive, File.ReadAllBytes(inputPath));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public async Task InstallationsCleanUpOnlyTheirOwnDownloads()
    {
        using var client = new HttpClient(new ManifestHandler());
        var token = TestContext.Current.CancellationToken;
        var root = Directory.CreateTempSubdirectory();

        async Task<GameFile> Plan(string directory)
        {
            var path = new MinecraftPath(Path.Combine(root.FullName, directory));
            var extractor = new LegacyJavaFileExtractor(client, new MinecraftJavaPathResolver(path));
            var context = new RulesEvaluatorContext(LauncherOSRule.Current);
            return Assert.Single(await extractor.Extract(path, null!, context, token));
        }

        var first = await Plan("first");
        var parent = await Plan("first");
        var second = await Plan("second");
        try
        {
            Assert.Equal(first, parent, GameFilePathComparer.Default);
            Assert.NotEqual(first.Path, second.Path);

            var temp = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
            Assert.Equal(temp, Path.GetDirectoryName(first.Path));
            Assert.Equal(temp, Path.GetDirectoryName(second.Path));
            File.WriteAllBytes(first.Path!, Archive);
            File.WriteAllBytes(second.Path!, Archive);
            var cancelled = new CancellationToken(true);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => first.ExecuteUpdateTask(cancelled).AsTask());
            Assert.False(File.Exists(first.Path));
            Assert.True(File.Exists(second.Path));

            var task = Assert.Single(second.UpdateTask.OfType<LegacyJavaExtractionTask>());
            await task.Execute(second, token);
            Assert.False(File.Exists(second.Path));
            Assert.Equal("ok", File.ReadAllText(Path.Combine(task.ExtractTo, "bin", "sample")));
        }
        finally
        {
            File.Delete(first.Path!);
            File.Delete(second.Path!);
            root.Delete(true);
        }
    }

    private sealed class ManifestHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var os = LauncherOSRule.Current;
            var json = $$"""
                { "{{os.Name}}": { "{{os.Arch}}": { "jre": { "url": "https://example.org/archive" } } } }
                """;
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
        }
    }
}
