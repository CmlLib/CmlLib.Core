namespace CmlLib.Core.Internals;

internal static class SevenZipWrapper
{
    public static void DecompressFileLZMA(string inFile, string outFile)
    {
        using var reader = new BinaryReader(File.OpenRead(inFile));
        var properties = reader.ReadBytes(5);
        var fileLengthBytes = reader.ReadBytes(8);
        if (properties.Length != 5 || fileLengthBytes.Length != 8)
            throw new InvalidDataException("Incomplete LZMA header.");

        var fileLength = BitConverter.ToInt64(fileLengthBytes, 0);
        var coder = new SevenZip.Compression.LZMA.Decoder();
        coder.SetDecoderProperties(properties);

        using var output = File.Create(outFile);
        coder.Code(reader.BaseStream, output, reader.BaseStream.Length, fileLength, null);
    }
}
