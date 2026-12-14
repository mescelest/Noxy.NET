using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

// What the screens read from the filter. They hand out the filter's own instances, so a selection only changes when what it shows changed.
public static class FilterSelectors
{
    // Null when the filter has no group of that ID.
    public static Func<FilterState, FilterGroup?> SelectGroup(Guid groupID) => state => state.Filter.GroupList.FirstOrDefault(x => x.ID == groupID);

    // Null when the group has no block of that ID, or there is no such group.
    public static Func<FilterState, FilterBlock?> SelectBlock(Guid groupID, Guid blockID) => state => SelectGroup(groupID)(state)?.BlockList.FirstOrDefault(x => x.ID == blockID);

    // A new list each time: select it with IsSameList.
    public static Func<FilterState, IReadOnlyList<Guid>> SelectGroupIDList() => state => [.. state.Filter.GroupList.Select(x => x.ID)];

    public static bool IsSameList(IReadOnlyList<Guid> a, IReadOnlyList<Guid> b) => a.SequenceEqual(b);

    public static Func<FilterState, IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>> SelectColorCollection() => state => state.Filter.CustomColorCollection;

    public static Func<FilterState, IReadOnlyList<FilterColor>> SelectColorList(FilterColorTypeEnum type) => state => state.Filter.GetColorList(type);
}
