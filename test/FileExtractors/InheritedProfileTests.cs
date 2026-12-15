using System.Text.Json;
using CmlLib.Core.FileExtractors;
using CmlLib.Core.Files;
using CmlLib.Core.Installers;
using CmlLib.Core.Java;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Rules;
using CmlLib.Core.Version;
using Moq;

namespace CmlLib.Core.Test.FileExtractors;

public class InheritedProfileTests
{
    [Fact]
    public void MutableProfileHonorsExplicitMainJarId()
    {
        var parent = new MinecraftVersion("base") { Client = new MFileMetadata() };
        var child = new MinecraftVersion("mod") { ParentVersion = parent };

        Assert.Equal("base", child.MainJarId);
        parent.MainJarId = "parent-override";
        Assert.Equal("parent-override", child.MainJarId);
        child.MainJarId = "local";
        Assert.Equal("local", child.MainJarId);
    }

    [Fact]
    public void MutableSelfReferenceThrowsDependencyException()
    {
        var child = new MinecraftVersion("mod");
        child.ParentVersion = child;

        Assert.Throws<VersionDependencyException>(() => child.MainJarId);
    }

    [Fact]
    public void DistinctProfilesWithSameIdCanInheritFromCustomVersion()
    {
        var supplier = new Mock<IVersion>(MockBehavior.Strict);
        supplier.SetupGet(v => v.MainJarId).Returns("custom");
        var parent = new MinecraftVersion("alias") { ParentVersion = supplier.Object };
        var child = new MinecraftVersion("alias") { ParentVersion = parent };

        Assert.Equal("custom", child.MainJarId);
    }

    [Theory]
    [InlineData("", "base", "base", "delta")]
    [InlineData(""" "jar":"custom", """, "custom", "base", "delta")]
    [InlineData("""
        "javaVersion":{"component":"gamma","majorVersion":17},
        "downloads":{"client":{"url":"https://example.test/mod","sha1":"mod"}},
        """, "mod", "mod", "gamma")]
    public async Task InstallMatchesLaunch(string overrides, string jar, string hash, string runtime)
    {
        using var parent = new JsonVersion(JsonDocument.Parse("""
            {"id":"base","javaVersion":{"component":"delta","majorVersion":21},
             "downloads":{"client":{"url":"https://example.test/base","sha1":"base"}}}
            """), new());
        using var child = new JsonVersion(JsonDocument.Parse($$$"""
            {"id":"mod","inheritsFrom":"base",{{{overrides}}}
             "mainClass":"example.Main","arguments":{"jvm":[
             "-DignoreList=forge-,${version_name}.jar","-Dprofile=${version_name}"]}}
            """), new()) { ParentVersion = parent };

        var path = new MinecraftPath(Path.GetFullPath("game"));
        var parameters = MinecraftLauncherParameters.CreateDefault(path);
        var installer = new Mock<IGameInstaller>();
        parameters.GameInstaller = installer.Object;
        var handler = new ManifestHandler();
        using var http = new HttpClient(handler);
        parameters.FileExtractors = new FileExtractorCollection
        {
            new ClientFileExtractor(),
            new JavaFileExtractor(http, new MinecraftJavaPathResolver(path))
        };
        var launcher = new MinecraftLauncher(parameters)
        {
            RulesContext = new(new LauncherOSRule(LauncherOSRule.Windows, LauncherOSRule.X64, ""))
        };

        await launcher.InstallAsync(child, TestContext.Current.CancellationToken);
        using var process = launcher.BuildProcess(child, new MLaunchOption { NativesDirectory = path.BasePath });

        var files = Assert.IsAssignableFrom<IEnumerable<GameFile>>(Assert.Single(installer.Invocations).Arguments[0]);
        var jarPath = path.GetVersionJarPath(jar);
        Assert.Collection(files, client =>
        {
            Assert.Equal(jarPath, client.Path);
            Assert.Equal(hash, client.Hash);
        }, java => Assert.Equal(process.StartInfo.FileName, java.Path));
        Assert.Equal(1, handler.IndexRequests);
        Assert.Contains(runtime, process.StartInfo.FileName);
        Assert.Contains(jarPath, process.StartInfo.Arguments);
        Assert.Contains($"-DignoreList=forge-,{jar}.jar", process.StartInfo.Arguments);
        Assert.Contains("-Dprofile=mod", process.StartInfo.Arguments);
    }

    private sealed class ManifestHandler : HttpMessageHandler
    {
        public int IndexRequests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string json;
            if (request.RequestUri!.AbsolutePath == "/runtime")
                json = """{"files":{"bin/javaw.exe":{"type":"file"}}}""";
            else
            {
                IndexRequests++;
                json = """
                    {"windows-x64":{
                      "delta":[{"manifest":{"url":"https://example.test/runtime"}}],
                      "gamma":[{"manifest":{"url":"https://example.test/runtime"}}]}}
                    """;
            }
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
        }
    }
}
