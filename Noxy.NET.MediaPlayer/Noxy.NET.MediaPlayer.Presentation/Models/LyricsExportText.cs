using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The file an exported set of lyrics is: the text as it is stored, and for timed lyrics (an .lrc) with the title, artist and album as headers when the file has none of its own, so it carries its names to wherever it goes. The text itself is never rewritten, so nothing of it is lost.
public static class LyricsExportText
{
    private const string LrcExtension = ".lrc";
    private const string TextExtension = ".txt";

    public static (string Text, string Extension) Build(ResponseLyricsSource source)
    {
        if (!source.IsTimed) return (source.Text, TextExtension);

        HashSet<string> haveSet = [.. LrcDocument.Parse(source.Text, false).HeaderList.Where(x => x.Value.Length > 0).Select(x => x.Name)];

        List<string> rowList = [];
        AddHeader(rowList, haveSet, "ti", source.Title);
        AddHeader(rowList, haveSet, "ar", source.Artist);
        AddHeader(rowList, haveSet, "al", source.Album);
        if (source.Text.Length > 0) rowList.Add(source.Text);

        return (string.Join('\n', rowList), LrcExtension);
    }

    private static void AddHeader(List<string> rowList, HashSet<string> haveSet, string name, string? value)
    {
        string oneLine = value?.ReplaceLineEndings(" ").Trim() ?? string.Empty;
        if (oneLine.Length > 0 && !haveSet.Contains(name)) rowList.Add($"[{name}:{oneLine}]");
    }
}
