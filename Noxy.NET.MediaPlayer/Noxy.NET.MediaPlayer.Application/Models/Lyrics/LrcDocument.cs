using System.Globalization;
using System.Text.RegularExpressions;

namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// Lyrics read from LRC text, or from plain text, which is the same thing with no stamps. Any text is accepted: parsing never throws.
public sealed partial class LrcDocument
{
    // The most a stamp can say: 99 minutes, 59 seconds and 99 hundredths.
    private const long MaxHundredths = 99 * 6000 + 59 * 100 + 99;

    // An offset past a day is nonsense, and keeps the arithmetic far from the limits of a TimeSpan.
    private const double MaxOffsetMilliseconds = 86_400_000;

    private static readonly HashSet<string> HeaderNameSet = new(["ti", "ar", "al", "au", "by", "length", "offset", "re", "ve"], StringComparer.OrdinalIgnoreCase);

    private LrcDocument(List<LrcHeader> headerList, List<LrcLine> lineList)
    {
        HeaderList = headerList;
        LineList = lineList;
    }

    public string? Title => HeaderValue("ti");
    public string? Artist => HeaderValue("ar");
    public string? Album => HeaderValue("al");

    // Every header of the file in the order it was written, the ones this app knows and the others. A name is in lower case.
    public IReadOnlyList<LrcHeader> HeaderList { get; }

    // The lines in time order when the document was read with its offset applied (a line with no stamp stays right after the line it followed in the text); as written when it was read raw or made with Create.
    public IReadOnlyList<LrcLine> LineList { get; }

    public bool IsTimed => LineList.Any(x => x.Start is not null);

    // Reads the text for playing it: the offset header is applied to the stamps and the lines are in time order. Raw (applyOffset false) reads it for editing: the stamps are as written, the offset is only a header, and the lines are in the order of the file.
    public static LrcDocument Parse(string text, bool applyOffset = true)
    {
        List<LrcHeader> headerList = [];
        List<(TimeSpan SortKey, TimeSpan? Start, string Text)> entryList = [];
        TimeSpan lastKey = TimeSpan.Zero;

        // The headers of an LRC file are at the top: a name this app does not know is a header only before the first line of lyrics.
        bool hasLyrics = false;

        foreach (string rawLine in text.TrimStart((char)0xFEFF).Split(["\r\n", "\n", "\r"], StringSplitOptions.None))
        {
            string rest = rawLine.Trim();
            List<TimeSpan> stampList = [];
            bool wasHeader = false;

            while (BracketRegex().Match(rest) is { Success: true } bracket)
            {
                string content = bracket.Groups[1].Value;
                if (TryParseStamp(content, out TimeSpan stamp))
                {
                    stampList.Add(stamp);
                }
                else if (stampList.Count == 0 && HeaderRegex().Match(content) is { Success: true } header && IsHeaderName(header.Groups[1].Value, hasLyrics))
                {
                    headerList.Add(new(header.Groups[1].Value.ToLowerInvariant(), header.Groups[2].Value.Trim()));
                    wasHeader = true;
                }
                else
                {
                    break;
                }

                rest = rest[bracket.Length..].TrimStart();
            }

            if (wasHeader) continue;

            string lineText = WordStampRegex().Replace(rest, string.Empty).Trim();
            if (lineText.Length > 0 || stampList.Count > 0) hasLyrics = true;

            if (stampList.Count == 0)
            {
                entryList.Add((lastKey, null, lineText));
                continue;
            }

            foreach (TimeSpan stamp in stampList) entryList.Add((stamp, stamp, lineText));
            lastKey = stampList[^1];
        }

        bool timed = entryList.Any(x => x.Start is not null);

        // A timed file has no use for blank unstamped lines.
        IEnumerable<(TimeSpan SortKey, TimeSpan? Start, string Text)> keptList = entryList.Where(x => !timed || x.Start is not null || x.Text.Length > 0);

        List<LrcLine> lineList;
        if (applyOffset)
        {
            TimeSpan offset = OffsetOf(headerList);

            // OrderBy is stable, so equal times and unstamped lines keep the order of the text.
            lineList = [.. keptList.OrderBy(x => x.SortKey).Select(x => new LrcLine(x.Start is { } start ? Max(start - offset, TimeSpan.Zero) : null, x.Text))];
        }
        else
        {
            lineList = [.. keptList.Select(x => new LrcLine(x.Start, x.Text))];
        }

        // Plain text ends at its last line with something on it.
        while (lineList.Count > 0 && lineList[^1] is { Start: null, Text.Length: 0 }) lineList.RemoveAt(lineList.Count - 1);
        while (lineList.Count > 0 && lineList[0] is { Start: null, Text.Length: 0 }) lineList.RemoveAt(0);

        return new(headerList, lineList);
    }

    // A document made of these headers and lines, in this order: nothing is sorted and no offset is applied.
    public static LrcDocument Create(IEnumerable<LrcHeader> headerList, IEnumerable<LrcLine> lineList)
    {
        return new([.. headerList], [.. lineList]);
    }

    // The text as an LRC file: the headers that have a value, then the lines, a line with a time as [mm:ss.xx]text and one without as its bare text. A document with no timed line is plain text. Rows never contain a line break of their own.
    public string ToText()
    {
        bool timed = IsTimed;
        List<string> rowList = [];

        foreach (LrcHeader header in HeaderList)
        {
            if (!string.IsNullOrWhiteSpace(header.Value)) rowList.Add($"[{header.Name}:{OneLine(header.Value)}]");
        }

        foreach (LrcLine line in LineList) rowList.Add(timed && line.Start is { } start ? $"[{FormatStamp(start)}]{OneLine(line.Text)}" : OneLine(line.Text));

        return string.Join('\n', rowList);
    }

    // The time as mm:ss.xx, rounded to hundredths and held between 00:00.00 and 99:59.99.
    public static string FormatStamp(TimeSpan time)
    {
        long hundredths = Math.Clamp((long)Math.Round(time.TotalSeconds * 100, MidpointRounding.AwayFromZero), 0, MaxHundredths);

        return $"{hundredths / 6000:00}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
    }

    // The value of the last header of the name; none when it has no value.
    private string? HeaderValue(string name)
    {
        LrcHeader? header = HeaderList.LastOrDefault(x => x.Name == name);

        return header is { Value.Length: > 0 } ? header.Value : null;
    }

    private static bool IsHeaderName(string name, bool hasLyrics)
    {
        return HeaderNameSet.Contains(name) || (!hasLyrics && UnknownHeaderNameRegex().IsMatch(name));
    }

    private static TimeSpan OffsetOf(List<LrcHeader> headerList)
    {
        LrcHeader? header = headerList.LastOrDefault(x => x.Name == "offset");

        return header is not null && double.TryParse(header.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double milliseconds) && double.IsFinite(milliseconds)
            ? TimeSpan.FromMilliseconds(Math.Clamp(milliseconds, -MaxOffsetMilliseconds, MaxOffsetMilliseconds))
            : TimeSpan.Zero;
    }

    private static string OneLine(string text) => text.ReplaceLineEndings(" ").Trim();

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;

    private static bool TryParseStamp(string content, out TimeSpan stamp)
    {
        stamp = TimeSpan.Zero;

        if (StampRegex().Match(content) is not { Success: true } match) return false;

        double seconds = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) * 60.0 + int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        if (match.Groups[3].Success) seconds += double.Parse($"0.{match.Groups[3].Value}", CultureInfo.InvariantCulture);

        stamp = TimeSpan.FromSeconds(seconds);
        return true;
    }

    [GeneratedRegex(@"^\[([^\]]*)\]")]
    private static partial Regex BracketRegex();

    // ASCII digits only: \d also matches the digits of other scripts, which the number parsing would then refuse.
    [GeneratedRegex(@"^([0-9]{1,6}):([0-9]{1,2})(?:[.:]([0-9]{1,3}))?$")]
    private static partial Regex StampRegex();

    [GeneratedRegex(@"^([A-Za-z]+):(.*)$")]
    private static partial Regex HeaderRegex();

    // A name this app does not know, as the tools that write LRC files give them: lower case letters.
    [GeneratedRegex(@"^[a-z]{1,10}$")]
    private static partial Regex UnknownHeaderNameRegex();

    [GeneratedRegex(@"<[0-9]{1,6}:[0-9]{1,2}(?:[.:][0-9]{1,3})?>")]
    private static partial Regex WordStampRegex();
}
