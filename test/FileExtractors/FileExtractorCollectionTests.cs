using CmlLib.Core.FileExtractors;

namespace CmlLib.Core.Test.FileExtractors;

public class FileExtractorCollectionTests
{
    [Fact]
    public void RemoveAt_RemovesOnlyTheSpecifiedOccurrence()
    {
        var client = new ClientFileExtractor();
        var log = new LogFileExtractor();
        var extractors = new FileExtractorCollection { client, log, client };

        extractors.RemoveAt(2);

        Assert.Collection(extractors,
            item => Assert.Same(client, item),
            item => Assert.Same(log, item));
    }
}
