using System.Text;

namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// The text of an uploaded lyrics file. Files come in more than one encoding: a byte order mark says which, else the bytes are UTF-8 when they are valid UTF-8, else the file is taken as Windows-1252, which is what old Western editors wrote. Other legacy encodings cannot be told apart by looking at the bytes, so those files come out garbled.
public static class LyricsFileText
{
    private const int WindowsLatinCodePage = 1252;

    private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);

    static LyricsFileText()
    {
        // Windows-1252 is not built into .NET Core; the provider makes it available.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static string Decode(byte[] bytes)
    {
        if (bytes.Length == 0) return string.Empty;

        if (bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble)) return StrictUtf8.GetString(bytes, Encoding.UTF8.Preamble.Length, bytes.Length - Encoding.UTF8.Preamble.Length);
        if (bytes.AsSpan().StartsWith(Encoding.Unicode.Preamble)) return Encoding.Unicode.GetString(bytes, Encoding.Unicode.Preamble.Length, bytes.Length - Encoding.Unicode.Preamble.Length);
        if (bytes.AsSpan().StartsWith(Encoding.BigEndianUnicode.Preamble)) return Encoding.BigEndianUnicode.GetString(bytes, Encoding.BigEndianUnicode.Preamble.Length, bytes.Length - Encoding.BigEndianUnicode.Preamble.Length);

        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(WindowsLatinCodePage).GetString(bytes);
        }
    }
}
