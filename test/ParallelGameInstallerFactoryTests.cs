using CmlLib.Core.Installers;

namespace CmlLib.Core.Test;

public class ParallelGameInstallerFactoryTests
{
    [Fact]
    public void CreateAsCoreCount_ClampsDownloaderCountToFourThroughEight()
    {
        using var client = new HttpClient();
        var installer = ParallelGameInstaller.CreateAsCoreCount(client);

        Assert.Equal(Math.Clamp(Environment.ProcessorCount, 4, 8), installer.MaxDownloader);
    }
}
