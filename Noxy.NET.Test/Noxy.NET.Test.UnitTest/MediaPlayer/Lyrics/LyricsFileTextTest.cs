using System.Text;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class LyricsFileTextTest
{
    [Fact]
    public void Decode_Utf8_IsReadAsIs()
    {
        Assert.Equal("café 歌词", LyricsFileText.Decode(Encoding.UTF8.GetBytes("café 歌词")));
    }

    [Fact]
    public void Decode_Utf8WithABom_DropsTheBom()
    {
        Assert.Equal("[ti:T]", LyricsFileText.Decode([0xEF, 0xBB, 0xBF, .. "[ti:T]"u8]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Decode_Utf16WithABom_IsRead(bool bigEndian)
    {
        Encoding encoding = new UnicodeEncoding(bigEndian, true);

        Assert.Equal("café 歌词", LyricsFileText.Decode([.. encoding.GetPreamble(), .. encoding.GetBytes("café 歌词")]));
    }

    [Fact]
    public void Decode_BytesThatAreNotUtf8_AreReadAsWindows1252()
    {
        // "café" and "Müller" as a Windows-1252 file holds them: one byte for the accented letter.
        byte[] bytes = [.. "[ti:caf"u8, 0xE9, .. " M"u8, 0xFC, .. "ller]"u8];

        Assert.Equal("[ti:café Müller]", LyricsFileText.Decode(bytes));
    }

    [Fact]
    public void Decode_NoBytes_IsEmpty()
    {
        Assert.Equal(string.Empty, LyricsFileText.Decode([]));
    }

    [Fact]
    public void Decode_RubbishBytes_NeverThrows()
    {
        Exception? exception = Record.Exception(() => LyricsFileText.Decode([0xFF, 0xFE, 0xFD, 0x81, 0x8D, 0x00, 0xC3]));

        Assert.Null(exception);
    }
}
