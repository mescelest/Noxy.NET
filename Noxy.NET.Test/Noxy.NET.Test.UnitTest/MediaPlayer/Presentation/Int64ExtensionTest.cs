using System.Globalization;
using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class Int64ExtensionTest
{
    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1023L, "1023 B")]
    [InlineData(1024L, "1 KB")]
    [InlineData(1536L, "1.5 KB")]
    [InlineData(5L * 1024 * 1024, "5 MB")]
    [InlineData(3L * 1024 * 1024 * 1024, "3 GB")]
    [InlineData(2048L * 1024 * 1024 * 1024 * 1024, "2048 TB")]
    public void ToSizeText_UsesTheLargestUnitUnder1024_WithOneDecimalAtMost(long bytes, string expected)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            Assert.Equal(expected, bytes.ToSizeText());
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
