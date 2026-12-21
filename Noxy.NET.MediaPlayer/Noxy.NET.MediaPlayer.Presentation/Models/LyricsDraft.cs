using System.Globalization;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The lyrics of the editor: the headers of the file and its lines, with what the page does to them. It reads a file as it is written (the stamps without the offset, the lines in the order of the file) and writes one back, so what the page does not show (other headers, the offset) comes out as it went in.
public sealed class LyricsDraft
{
    // The headers the editor has a field for, in the order a file is written; the others follow them in the order they had.
    private static readonly string[] FieldNameList = ["ti", "ar", "al", "au", "by", "length", "offset"];

    private readonly List<LrcHeader> _headerList;
    private readonly List<LyricsDraftLine> _lineList;
    private string _savedText = string.Empty;

    private LyricsDraft(List<LrcHeader> headerList, List<LyricsDraftLine> lineList)
    {
        _headerList = headerList;
        _lineList = lineList;
    }

    public static LyricsDraft FromText(string text)
    {
        LrcDocument document = LrcDocument.Parse(text, false);
        LyricsDraft draft = new([.. document.HeaderList], [.. document.LineList.Select(x => new LyricsDraftLine(Guid.CreateVersion7(), x.Start is { } start ? LyricsTime.Step(start, TimeSpan.Zero) : null, x.Text))]);
        draft._savedText = draft.ToText();

        return draft;
    }

    public string? Title { get => Get("ti"); set => Set("ti", value); }
    public string? Artist { get => Get("ar"); set => Set("ar", value); }
    public string? Album { get => Get("al"); set => Set("al", value); }

    // The author of the lyrics ([au:]), who made the file ([by:]) and the length of the song as the file says it ([length:]).
    public string? Author { get => Get("au"); set => Set("au", value); }
    public string? MadeBy { get => Get("by"); set => Set("by", value); }
    public string? Length { get => Get("length"); set => Set("length", value); }

    // The header [offset:]: how many milliseconds earlier the lines are shown when the lyrics are followed. It is only that header and never touches a line; none when the file has none or it is not a number.
    public int? OffsetMilliseconds { get => int.TryParse(Get("offset"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int milliseconds) ? milliseconds : null; set => Set("offset", value?.ToString(CultureInfo.InvariantCulture)); }

    public IReadOnlyList<LyricsDraftLine> LineList => _lineList;

    // Differs from the text when the draft was read, or last marked saved.
    public bool IsDirty => ToText() != _savedText;

    public void MarkSaved()
    {
        _savedText = ToText();
    }

    // Puts a match of the online lookup in the draft: its lines replace the lines (and its offset replaces the offset, since the stamps go with it), and the title, artist and album are filled in where the draft has none. Nothing is saved.
    public void ImportLookup(ResponseLyricsLookup candidate)
    {
        LyricsDraft imported = FromText(candidate.Text);

        _lineList.Clear();
        _lineList.AddRange(imported._lineList);
        OffsetMilliseconds = imported.OffsetMilliseconds;

        if (string.IsNullOrWhiteSpace(Title)) Title = candidate.Title;
        if (string.IsNullOrWhiteSpace(Artist)) Artist = candidate.Artist;
        if (string.IsNullOrWhiteSpace(Album)) Album = candidate.Album;
    }

    // A new line with no time, at the index (the end when none, held inside the list).
    public LyricsDraftLine Add(string text = "", int? index = null)
    {
        LyricsDraftLine line = new(Guid.CreateVersion7(), null, text);
        _lineList.Insert(ClampIndex(index ?? _lineList.Count), line);

        return line;
    }

    public void Remove(Guid key)
    {
        _lineList.RemoveAll(x => x.Key == key);
    }

    // The line goes to the index it has in the list once it is taken out (the end or the start when the index is outside).
    public void Move(Guid key, int newIndex)
    {
        if (Find(key) is not { } line) return;

        _lineList.Remove(line);
        _lineList.Insert(ClampIndex(newIndex), line);
    }

    public void SetText(Guid key, string text)
    {
        if (Find(key) is { } line) line.Text = text;
    }

    // To hundredths and between 00:00.00 and 99:59.99; none makes the line plain text.
    public void SetTime(Guid key, TimeSpan? time)
    {
        if (Find(key) is { } line) line.Time = time is { } value ? LyricsTime.Step(value, TimeSpan.Zero) : null;
    }

    // A line with no time starts from zero.
    public void Step(Guid key, TimeSpan delta)
    {
        if (Find(key) is { } line) line.Time = LyricsTime.Step(line.Time, delta);
    }

    // The position cut off (not rounded up) to the decimals of a second: 0 is the whole second, 1 tenths and 2 hundredths, which is as fine as a line time goes.
    public void Stamp(Guid key, TimeSpan position, int decimals = 2)
    {
        long unitTicks = decimals switch
        {
            <= 0 => TimeSpan.TicksPerSecond,
            1 => TimeSpan.TicksPerSecond / 10,
            _ => 0
        };

        SetTime(key, unitTicks > 0 ? TimeSpan.FromTicks(position.Ticks - position.Ticks % unitTicks) : position);
    }

    // The line the song is at: the last timed line that has started at the position, as the viewer works it out, or none before the first one. A line with no time is passed over; the lines are in time order, so the search stops at the first one that starts later.
    public Guid? CurrentKeyAt(TimeSpan position)
    {
        Guid? current = null;
        foreach (LyricsDraftLine line in _lineList)
        {
            if (line.Time is not { } time) continue;
            if (time > position) break;

            current = line.Key;
        }

        return current;
    }

    // Each row that has something in it becomes a line (the stamps at the start of a row become the times, one line for each), and the lines go in at the index, in order. A row that is only a header is no line. Returns the new lines.
    public List<LyricsDraftLine> Paste(string text, int? index = null)
    {
        List<LyricsDraftLine> addedList = [];
        foreach (string row in text.Split(["\r\n", "\n", "\r"], StringSplitOptions.None))
        {
            if (string.IsNullOrWhiteSpace(row)) continue;

            foreach (LrcLine line in LrcDocument.Parse(row, false).LineList) addedList.Add(new(Guid.CreateVersion7(), line.Start is { } start ? LyricsTime.Step(start, TimeSpan.Zero) : null, line.Text));
        }

        _lineList.InsertRange(ClampIndex(index ?? _lineList.Count), addedList);
        return addedList;
    }

    // Every line of the keys that has a time moves by the delta, none below zero. A line with no time stays as it is, and so does the offset header.
    public void Shift(IEnumerable<Guid> keys, TimeSpan delta)
    {
        HashSet<Guid> keySet = [.. keys];
        foreach (LyricsDraftLine line in _lineList.Where(x => keySet.Contains(x.Key) && x.Time is not null)) line.Time = LyricsTime.Step(line.Time, delta);
    }

    // The lines of the keys become plain text.
    public void ClearTime(IEnumerable<Guid> keys)
    {
        HashSet<Guid> keySet = [.. keys];
        foreach (LyricsDraftLine line in _lineList.Where(x => keySet.Contains(x.Key))) line.Time = null;
    }

    // The place of the line in the list; -1 for a key that is not here.
    public int IndexOf(Guid key) => _lineList.FindIndex(x => x.Key == key);

    // The file: the headers (the ones with a field first), then the lines in the order they have here.
    public string ToText()
    {
        IEnumerable<LrcHeader> headerList = _headerList.OrderBy(x => Array.IndexOf(FieldNameList, x.Name) is var index and >= 0 ? index : FieldNameList.Length);

        return LrcDocument.Create(headerList, _lineList.Select(x => new LrcLine(x.Time, x.Text))).ToText();
    }

    private LyricsDraftLine? Find(Guid key) => _lineList.FirstOrDefault(x => x.Key == key);

    private int ClampIndex(int index) => Math.Clamp(index, 0, _lineList.Count);

    // The value of the last header of the name; none when there is none or it is empty.
    private string? Get(string name)
    {
        LrcHeader? header = _headerList.LastOrDefault(x => x.Name == name);

        return header is { Value.Length: > 0 } ? header.Value : null;
    }

    // The header takes the value, in place of any it had; a blank value takes it away.
    private void Set(string name, string? value)
    {
        _headerList.RemoveAll(x => x.Name == name);

        string trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length > 0) _headerList.Add(new(name, trimmed));
    }
}
