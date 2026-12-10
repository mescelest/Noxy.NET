using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Noxy.NET.MusicTool.Models;

// Which songs of a playlist to get, by their index starting at 1, such as "1,3,5-8".
public sealed record SongSelection
{
    private SongSelection(string? argument) => Argument = argument;

    public static SongSelection All { get; } = new((string?)null);

    // As the tool takes it. Null means every song.
    public string? Argument { get; }

    public static bool TryParse(string? text, [NotNullWhen(true)] out SongSelection? selection)
    {
        selection = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            selection = All;
            return true;
        }

        List<string> partList = [];
        foreach (string part in text.Split(','))
        {
            string[] boundList = part.Split('-', StringSplitOptions.TrimEntries);
            if (boundList.Length > 2) return false;
            if (!TryParseIndex(boundList[0], out int first)) return false;
            if (boundList.Length == 2 && (!TryParseIndex(boundList[1], out int last) || last < first)) return false;

            partList.Add(string.Join('-', boundList));
        }

        selection = new(string.Join(',', partList));
        return true;
    }

    private static bool TryParseIndex(string text, out int index)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out index) && index >= 1;
    }
}
