using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

// What the screens read from the library. A selection only changes when what it shows changed: the results compare by the instances they hold.
public static class LibrarySelectors
{
    // Null when no filter is open.
    public static Func<LibraryState, ResolvedFilter?> SelectOpenFilter() => state => state.OpenFilterID is { } id ? state.Library.ResolveFilter(id) : null;

    // Null when the library has no group of that ID.
    public static Func<LibraryState, ResolvedGroup?> SelectGroup(Guid groupID) => state => state.Library.ResolveGroup(groupID);

    // Null when the library has no block of that ID.
    public static Func<LibraryState, FilterBlock?> SelectBlock(Guid blockID) => state => state.Library.TryGetBlock(blockID, out FilterBlock? block) ? block : null;

    // The groups of the open filter, in order. A new list each time: select it with IsSameList.
    public static Func<LibraryState, IReadOnlyList<Guid>> SelectGroupIDList() => state => state.OpenFilter is { } filter ? [.. filter.GroupRefList.Select(x => x.GroupID)] : [];

    public static bool IsSameList(IReadOnlyList<Guid> a, IReadOnlyList<Guid> b) => a.SequenceEqual(b);

    public static Func<LibraryState, IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>> SelectColorCollection() => state => state.Library.ColorCollection;

    public static Func<LibraryState, IReadOnlyList<FilterColor>> SelectColorList(FilterColorTypeEnum type) => state => state.Library.GetColorList(type);

    public static Func<LibraryState, IReadOnlyList<TrashEntry>> SelectTrashList() => state => state.Library.TrashList;
}
