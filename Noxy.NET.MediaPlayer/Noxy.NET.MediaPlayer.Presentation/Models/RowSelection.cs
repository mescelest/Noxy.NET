namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The rows the user has ticked in a table, by key, and the rules of ticking them. It never changes: a change gives a new selection (or this one, when nothing changed), so it can be Fluxor state or a page field, and a component can tell by reference that it changed.
// A key is what the page tells its rows apart by. The rows the search or a filter hides ("not shown") keep their ticks: only Keep and Clear drop keys.
public sealed class RowSelection
{
    public static RowSelection Empty { get; } = new(new HashSet<Guid>(), null);

    private RowSelection(IReadOnlySet<Guid> keySet, int? limit)
    {
        KeySet = keySet;
        Limit = limit;
    }

    // An empty selection that holds at most this many keys.
    public static RowSelection WithLimit(int limit) => new(new HashSet<Guid>(), limit);

    // These keys ticked. The limit is not applied to them: it is what Toggle and ToggleAll stop at.
    public static RowSelection Of(IEnumerable<Guid> keys, int? limit = null) => new(keys.ToHashSet(), limit);

    public IReadOnlySet<Guid> KeySet { get; }

    public int Count => KeySet.Count;

    // The most keys that can be ticked, or none for no limit.
    public int? Limit { get; }

    // How many more keys can be ticked; never below zero, and none without a limit.
    public int? Room => Limit is { } limit ? Math.Max(0, limit - Count) : null;

    public bool Contains(Guid key) => KeySet.Contains(key);

    // Unticking always works; ticking is ignored when the limit is full.
    public RowSelection Toggle(Guid key)
    {
        if (Contains(key)) return With(Without([key]));
        if (Room == 0) return this;

        return With([.. KeySet, key]);
    }

    // Unticks the shown keys when all of them are ticked; else ticks the shown keys that are not ticked, in order, until the limit.
    public RowSelection ToggleAll(IReadOnlyList<Guid> shownKeyList)
    {
        if (shownKeyList.Count == 0) return this;
        if (IsAllSelected(shownKeyList)) return With(Without(shownKeyList));

        HashSet<Guid> keySet = [.. KeySet];
        foreach (Guid key in shownKeyList)
        {
            if (Limit is { } limit && keySet.Count >= limit) break;

            keySet.Add(key);
        }

        return With(keySet);
    }

    // There is at least one shown key and every one of them is ticked.
    public bool IsAllSelected(IReadOnlyList<Guid> shownKeyList) => shownKeyList.Count > 0 && shownKeyList.All(Contains);

    // The ticked keys that are not shown.
    public int HiddenCount(IReadOnlyList<Guid> shownKeyList) => Count - shownKeyList.Distinct().Count(Contains);

    // What an action on the selection works through: the ticked shown keys in the order shown, then the ticked keys that are not shown.
    public List<Guid> OrderedKeyList(IReadOnlyList<Guid> shownKeyList)
    {
        List<Guid> shownTickedList = [.. shownKeyList.Where(Contains).Distinct()];

        return [.. shownTickedList, .. KeySet.Except(shownTickedList)];
    }

    // Drops the ticked keys that are not among these (rows that are gone).
    public RowSelection Keep(IEnumerable<Guid> keys)
    {
        HashSet<Guid> keySet = [.. KeySet];
        keySet.IntersectWith(keys);

        return With(keySet);
    }

    public RowSelection Clear() => KeySet.Count == 0 ? this : new(new HashSet<Guid>(), Limit);

    // How many of the keys are not ticked yet: what ticking them adds.
    public int NewKeyCount(IEnumerable<Guid> keys) => keys.Distinct().Count(x => !Contains(x));

    // Whether ticking all of the keys stays inside the limit.
    public bool CanAdd(IEnumerable<Guid> keys) => Room is not { } room || NewKeyCount(keys) <= room;

    private HashSet<Guid> Without(IEnumerable<Guid> keys)
    {
        HashSet<Guid> keySet = [.. KeySet];
        keySet.ExceptWith(keys);

        return keySet;
    }

    // This selection when the keys are the same ones, so a change that changed nothing is not a new selection.
    private RowSelection With(HashSet<Guid> keySet) => keySet.SetEquals(KeySet) ? this : new(keySet, Limit);
}
