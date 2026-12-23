using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

// A group or a filter changed in two places. Null when the two cannot be put together and the user has to choose.
public static class LibraryEntryMerge
{
    public static LibraryGroup? Group(LibraryGroup before, LibraryGroup mine, LibraryGroup theirs)
    {
        if (!TryPick(before.Name, mine.Name, theirs.Name, out string? name) || ListMerge.Of(before.BlockIDList, mine.BlockIDList, theirs.BlockIDList) is not { } blockIDList) return null;

        return theirs with { Name = name, BlockIDList = blockIDList };
    }

    public static Filter? Filter(Filter before, Filter mine, Filter theirs)
    {
        if (!TryPick(before.Name, mine.Name, theirs.Name, out string? name)) return null;
        if (ListMerge.Of(IDsOf(before), IDsOf(mine), IDsOf(theirs)) is not { } groupIDList) return null;

        List<FilterGroupRef> groupRefList = [];
        foreach (Guid id in groupIDList)
        {
            FilterGroupRef? mineRef = RefOf(mine, id);
            FilterGroupRef? theirsRef = RefOf(theirs, id);
            if (mineRef is null || theirsRef is null)
            {
                groupRefList.Add((mineRef ?? theirsRef)!);
                continue;
            }

            if (!TryPick(RefOf(before, id)?.IsEnabled, mineRef.IsEnabled, theirsRef.IsEnabled, out bool? isEnabled)) return null;
            groupRefList.Add(theirsRef with { IsEnabled = isEnabled == true });
        }

        return theirs with { Name = name, GroupRefList = groupRefList };
    }

    // The value of the side that changed it. False when both did, each to another one.
    private static bool TryPick<T>(T before, T mine, T theirs, out T picked)
    {
        EqualityComparer<T> comparer = EqualityComparer<T>.Default;
        picked = comparer.Equals(mine, before) ? theirs : mine;

        return comparer.Equals(mine, theirs) || comparer.Equals(mine, before) || comparer.Equals(theirs, before);
    }

    private static List<Guid> IDsOf(Filter filter) => [.. filter.GroupRefList.Select(x => x.GroupID)];

    private static FilterGroupRef? RefOf(Filter filter, Guid groupID) => filter.GroupRefList.FirstOrDefault(x => x.GroupID == groupID);
}
