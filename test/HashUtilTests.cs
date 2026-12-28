using CmlLib.Core.Utils;

namespace CmlLib.Core.Test;

public class HashUtilTests
{
    [Fact]
    public void ComputeSHA256HexHashesUtf8TextAsUppercaseHex()
    {
        Assert.Equal(
            "9611DF7746D53F92CBECA9D92DAF6C1820444527A4E4B770CBD525DBB50AB755",
            HashUtil.ComputeSHA256Hex("Java/☕"));
    }

    [Fact]
    public void ComputeFileSHA1ReturnsLowercaseHex()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, "abc"u8);
            Assert.Equal("a9993e364706816aba3e25717850c26c9cd0d89d", HashUtil.ComputeFileSHA1(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
