using Noxy.NET.MediaPlayer.Domain.Responses.Media;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The songs the user picks to couple to one set of lyrics: which are ticked, how many can be, and the list of songs the search narrows. The songs the lyrics already have come first and stay where they are while the user ticks, so a row does not jump under the pointer.
public sealed class LyricsSongChoice
{
    // The list stops here, and says how many more match; the search narrows it.
    public const int MaxShown = 200;

    private readonly List<ResponseMediaFile> _orderedList;
    private readonly HashSet<Guid> _tickedSet;

    public LyricsSongChoice(IEnumerable<ResponseMediaFile> songList, IReadOnlyCollection<Guid> coupledIDList, int limit)
    {
        Limit = limit;
        HashSet<Guid> coupledSet = [.. coupledIDList];
        _orderedList = [.. songList.OrderBy(x => coupledSet.Contains(x.ID) ? 0 : 1).ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.ID)];

        // A coupled song the library does not have (it was deleted) has nothing to show and nothing to keep.
        _tickedSet = [.. _orderedList.Where(x => coupledSet.Contains(x.ID)).Select(x => x.ID)];
    }

    public int Limit { get; }

    public string Search { get; set; } = string.Empty;

    public int TickedCount => _tickedSet.Count;

    // False when the limit is reached (or passed, by lyrics the upload coupled to more songs): such lyrics can only lose songs.
    public bool CanTickMore => _tickedSet.Count < Limit;

    public bool IsTicked(Guid id) => _tickedSet.Contains(id);

    // Ticks the song, or unticks it. False when it is ticking that the limit refuses; unticking always works.
    public bool Toggle(Guid id)
    {
        if (_tickedSet.Remove(id)) return true;
        if (!CanTickMore) return false;

        _tickedSet.Add(id);
        return true;
    }

    public IReadOnlyList<ResponseMediaFile> ShownList => [.. Matching.Take(MaxShown)];

    // How many songs match the search beyond the ones the list shows.
    public int HiddenCount => Math.Max(0, Matching.Count() - MaxShown);

    public List<Guid> TickedList => [.. _orderedList.Where(x => _tickedSet.Contains(x.ID)).Select(x => x.ID)];

    private IEnumerable<ResponseMediaFile> Matching
    {
        get
        {
            string search = Search.Trim();

            return search.Length == 0 ? _orderedList : _orderedList.Where(x => Contains(x.Title, search) || Contains(x.Artist, search) || Contains(x.Album, search));
        }
    }

    private static bool Contains(string? text, string search) => text?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
}
