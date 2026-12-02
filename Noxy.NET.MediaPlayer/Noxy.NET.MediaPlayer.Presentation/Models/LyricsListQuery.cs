using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the lyrics list shows of the lyrics there are: the rows that match the search, in the order of a column. Never changes: a change gives a new query.
public sealed record LyricsListQuery(string Search, LyricsColumnEnum Sort, bool Descending)
{
    public static LyricsListQuery Default { get; } = new(string.Empty, LyricsColumnEnum.Title, false);

    public LyricsListQuery WithSearch(string? search) => this with { Search = search ?? string.Empty };

    // The column that is sorted by goes the other way; another column starts ascending.
    public LyricsListQuery ToggleSort(LyricsColumnEnum column) => column == Sort ? this with { Descending = !Descending } : this with { Sort = column, Descending = false };

    // The rows whose title, artist or album contain the search (case does not matter), sorted; equal rows by title, then by ID, so the order is stable.
    public List<ResponseLyrics> Apply(IEnumerable<ResponseLyrics> rowList)
    {
        string search = Search.Trim();
        IEnumerable<ResponseLyrics> matchList = search.Length == 0 ? rowList : rowList.Where(x => Contains(x.Title, search) || Contains(x.Artist, search) || Contains(x.Album, search));

        IOrderedEnumerable<ResponseLyrics> ordered = Descending ? matchList.OrderByDescending(KeyOf, KeyComparer.Instance) : matchList.OrderBy(KeyOf, KeyComparer.Instance);

        return [.. ordered.ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.ID)];
    }

    private static bool Contains(string? text, string search) => text is not null && text.Contains(search, StringComparison.OrdinalIgnoreCase);

    private object KeyOf(ResponseLyrics row) => Sort switch
    {
        LyricsColumnEnum.Artist => row.Artist ?? string.Empty,
        LyricsColumnEnum.Album => row.Album ?? string.Empty,
        LyricsColumnEnum.Type => row.IsTimed ? 1 : 0,
        LyricsColumnEnum.Songs => row.SongCount,
        LyricsColumnEnum.Title => row.Title,
        _ => throw new InvalidEnumArgumentException(nameof(Sort), (int)Sort, typeof(LyricsColumnEnum))
    };

    private sealed class KeyComparer : IComparer<object>
    {
        public static KeyComparer Instance { get; } = new();

        public int Compare(object? x, object? y) => x is string a && y is string b ? StringComparer.OrdinalIgnoreCase.Compare(a, b) : Comparer<object>.Default.Compare(x!, y!);
    }
}
