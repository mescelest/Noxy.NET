using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Resources;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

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

    // Null when the library has no color of that ID.
    public static Func<LibraryState, FilterColor?> SelectColor(Guid colorID) => state => state.Library.TryGetColor(colorID, out FilterColor? color) ? color : null;

    // Null when the library has no filter of that ID.
    public static Func<LibraryState, Filter?> SelectFilter(Guid filterID) => state => state.Library.TryGetFilter(filterID, out Filter? filter) ? filter : null;

    public static Func<LibraryState, Guid?> SelectOpenFilterID() => state => state.OpenFilterID;

    // The groups of the open filter with their state in it, in order. A new list each time: select it with IsSameRefList.
    public static Func<LibraryState, IReadOnlyList<FilterGroupRef>> SelectGroupRefList() => state => state.OpenFilter is { } filter ? [.. filter.GroupRefList] : [];

    public static bool IsSameRefList(IReadOnlyList<FilterGroupRef> a, IReadOnlyList<FilterGroupRef> b) => a.SequenceEqual(b);

    // The names over an editor. A group or block that is not in the library has no name.
    public static Func<LibraryState, EditorNames> SelectEditorNames(Guid? groupID, Guid? blockID)
    {
        return state => new EditorNames(
            state.OpenFilter?.Name ?? string.Empty,
            groupID is { } g && state.Library.TryGetGroup(g, out LibraryGroup? group) ? group.Name : null,
            blockID is { } b && state.Library.TryGetBlock(b, out FilterBlock? block) ? block.Name : null);
    }

    // What uses the item, by name and in the order of the library. A new list each time: select it with IsSameUsage.
    public static Func<LibraryState, IReadOnlyList<UsageEntry>> SelectUsage(LibraryItemKindEnum kind, Guid id) => SelectUsage(kind, [id]);

    // What uses any of the items, each once: the delete of several items at once says what it costs together.
    public static Func<LibraryState, IReadOnlyList<UsageEntry>> SelectUsage(LibraryItemKindEnum kind, IReadOnlyList<Guid> idList)
    {
        LibraryItemKindEnum userKind = UsageEntry.UserKindOf(kind);

        return state => [.. UserIDList(state.Library, kind, idList).Select(x => new UsageEntry(x, userKind, NameOfUser(state.Library, userKind, x)))];
    }

    public static bool IsSameUsage(IReadOnlyList<UsageEntry> a, IReadOnlyList<UsageEntry> b) => a.SequenceEqual(b);

    // How many use the item. A number, so the hint on a row redraws only when it changes.
    public static Func<LibraryState, int> SelectUsageCount(LibraryItemKindEnum kind, Guid id) => SelectUsageCount(kind, [id]);

    public static Func<LibraryState, int> SelectUsageCount(LibraryItemKindEnum kind, IReadOnlyList<Guid> idList) => state => UserIDList(state.Library, kind, idList).Count;

    // The name of an item of any kind, as the user typed it. Empty when the item is not in the library or has no name.
    public static Func<LibraryState, string> SelectItemName(LibraryItemKindEnum kind, Guid id)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => state => state.Library.TryGetColor(id, out FilterColor? color) ? color.Name : string.Empty,
            LibraryItemKindEnum.Block => state => state.Library.TryGetBlock(id, out FilterBlock? block) ? block.Name : string.Empty,
            LibraryItemKindEnum.Group => state => state.Library.TryGetGroup(id, out LibraryGroup? group) ? group.Name : string.Empty,
            LibraryItemKindEnum.Filter => state => state.Library.TryGetFilter(id, out Filter? filter) ? filter.Name : string.Empty,
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem)
        };
    }

    public static Func<LibraryState, string> SelectOpenFilterName() => state => state.OpenFilter?.Name ?? string.Empty;

    // The lists of the library page. They are the library's own lists, so a list changes only when an item of its kind does.
    public static Func<LibraryState, IReadOnlyList<FilterBlock>> SelectBlockList() => state => state.Library.BlockList;

    public static Func<LibraryState, IReadOnlyList<LibraryGroup>> SelectGroupList() => state => state.Library.GroupList;

    public static Func<LibraryState, IReadOnlyList<Filter>> SelectFilterList() => state => state.Library.FilterList;

    // The groups of the open filter, in order. A new list each time: select it with IsSameList.
    public static Func<LibraryState, IReadOnlyList<Guid>> SelectGroupIDList() => state => state.OpenFilter is { } filter ? [.. filter.GroupRefList.Select(x => x.GroupID)] : [];

    public static bool IsSameList(IReadOnlyList<Guid> a, IReadOnlyList<Guid> b) => a.SequenceEqual(b);

    public static Func<LibraryState, IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>> SelectColorCollection() => state => state.Library.ColorCollection;

    public static Func<LibraryState, IReadOnlyList<FilterColor>> SelectColorList(FilterColorTypeEnum type) => state => state.Library.GetColorList(type);

    public static Func<LibraryState, IReadOnlyList<TrashEntry>> SelectTrashList() => state => state.Library.TrashList;

    // The rows of the trash, the newest deleted first. A new list each time: select it with IsSameTrashRowList.
    public static Func<LibraryState, IReadOnlyList<TrashRowInfo>> SelectTrashRowList() => state => [.. state.Library.TrashList.Reverse().Select(x => TrashRowInfo.Of(state.Library, x))];

    public static bool IsSameTrashRowList(IReadOnlyList<TrashRowInfo> a, IReadOnlyList<TrashRowInfo> b) => a.SequenceEqual(b);

    private static IReadOnlyList<Guid> UserIDList(Library library, LibraryItemKindEnum kind, IReadOnlyList<Guid> idList) => [.. idList.SelectMany(x => library.UsedBy(kind, x)).Distinct()];

    private static string NameOfUser(Library library, LibraryItemKindEnum userKind, Guid id)
    {
        return userKind switch
        {
            LibraryItemKindEnum.Block => NameOf(library.TryGetBlock(id, out FilterBlock? block) ? block.Name : null, PresentationTexts.UnnamedBlock),
            LibraryItemKindEnum.Group => NameOf(library.TryGetGroup(id, out LibraryGroup? group) ? group.Name : null, PresentationTexts.UnnamedGroup),
            LibraryItemKindEnum.Filter => NameOf(library.TryGetFilter(id, out Filter? filter) ? filter.Name : null, PresentationTexts.UnnamedFilter),
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(userKind), userKind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
            LibraryItemKindEnum.Color => throw new ArgumentOutOfRangeException(nameof(userKind), userKind, DomainTexts.AColorUsesNothing),
            _ => throw new ArgumentOutOfRangeException(nameof(userKind), userKind, DomainTexts.NotAKindOfLibraryItem)
        };
    }

    private static string NameOf(string? name, string unnamed) => string.IsNullOrWhiteSpace(name) ? unnamed : name;
}
