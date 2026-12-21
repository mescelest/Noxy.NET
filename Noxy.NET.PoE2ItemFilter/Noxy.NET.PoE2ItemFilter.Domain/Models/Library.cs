using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// What belongs to the user and not to one filter: colors, blocks, groups and the filters that use them. Every edit gives a new library; one that changes nothing gives this one.
public record Library
{
    public IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> ColorCollection { get; init => field = Colors.Of(value); } = Colors.Of(null);

    [AllowNull]
    public IReadOnlyList<FilterBlock> BlockList { get; init => field = value?.ToImmutableList() ?? ImmutableList<FilterBlock>.Empty; } = ImmutableList<FilterBlock>.Empty;

    [AllowNull]
    public IReadOnlyList<LibraryGroup> GroupList { get; init => field = value?.ToImmutableList() ?? ImmutableList<LibraryGroup>.Empty; } = ImmutableList<LibraryGroup>.Empty;

    [AllowNull]
    public IReadOnlyList<Filter> FilterList { get; init => field = value?.ToImmutableList() ?? ImmutableList<Filter>.Empty; } = ImmutableList<Filter>.Empty;

    [AllowNull]
    public IReadOnlyList<LibraryLink> LinkList { get; init => field = value?.ToImmutableList() ?? ImmutableList<LibraryLink>.Empty; } = ImmutableList<LibraryLink>.Empty;

    [AllowNull]
    public IReadOnlyList<TrashEntry> TrashList { get; init => field = value?.ToImmutableList() ?? ImmutableList<TrashEntry>.Empty; } = ImmutableList<TrashEntry>.Empty;

    // What a new user starts with: the three default colors, and a filter of one group of one block.
    public static Library Starter()
    {
        FilterBlock block = FilterBlock.Default;
        LibraryGroup group = new() { Name = DomainTexts.NewGroup, BlockIDList = [block.ID] };

        return new Library()
            .WithColor(FilterColorTypeEnum.Border, FilterColor.DefaultBorder)
            .WithColor(FilterColorTypeEnum.Text, FilterColor.DefaultText)
            .WithColor(FilterColorTypeEnum.Background, FilterColor.DefaultBackground)
            .WithBlock(block)
            .WithGroup(group)
            .WithFilter(new Filter { Name = DomainTexts.MyFilter, GroupRefList = [new() { GroupID = group.ID }] });
    }

    #region -- Lookup --

    public IReadOnlyList<FilterColor> GetColorList(FilterColorTypeEnum type) => ColorCollection.GetValueOrDefault(type, ImmutableList<FilterColor>.Empty);

    [JsonIgnore]
    public IEnumerable<FilterColor> AllColors => ColorCollection.Values.SelectMany(x => x);

    public bool TryGetColor(Guid id, [NotNullWhen(true)] out FilterColor? color)
    {
        color = AllColors.FirstOrDefault(x => x.ID == id);
        return color is not null;
    }

    public bool TryGetBlock(Guid id, [NotNullWhen(true)] out FilterBlock? block)
    {
        block = BlockList.FirstOrDefault(x => x.ID == id);
        return block is not null;
    }

    public bool TryGetGroup(Guid id, [NotNullWhen(true)] out LibraryGroup? group)
    {
        group = GroupList.FirstOrDefault(x => x.ID == id);
        return group is not null;
    }

    public bool TryGetFilter(Guid id, [NotNullWhen(true)] out Filter? filter)
    {
        filter = FilterList.FirstOrDefault(x => x.ID == id);
        return filter is not null;
    }

    public bool Contains(LibraryItemKindEnum kind, Guid id)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => TryGetColor(id, out _),
            LibraryItemKindEnum.Block => TryGetBlock(id, out _),
            LibraryItemKindEnum.Group => TryGetGroup(id, out _),
            LibraryItemKindEnum.Filter => TryGetFilter(id, out _),
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem)
        };
    }

    // The blocks of a group in its order. An ID with no block (a hand-edited file) is left out.
    public IEnumerable<FilterBlock> BlocksOf(LibraryGroup group) => group.BlockIDList.Select(id => TryGetBlock(id, out FilterBlock? block) ? block : null).OfType<FilterBlock>();

    // The group with its blocks, or null when there is no such group. A block ID with no block (a hand-edited file) is left out.
    public ResolvedGroup? ResolveGroup(Guid groupID) => TryGetGroup(groupID, out LibraryGroup? group) ? new ResolvedGroup(group, [.. BlocksOf(group)]) : null;

    // The filter with its groups. A group the filter names and the library does not have is left out.
    public ResolvedFilter? ResolveFilter(Guid filterID)
    {
        if (!TryGetFilter(filterID, out Filter? filter)) return null;

        return new ResolvedFilter(filter, [.. filter.GroupRefList.Select(x => ResolveGroup(x.GroupID)).OfType<ResolvedGroup>()]);
    }

    #endregion -- Lookup --

    #region -- Usage --

    // The IDs of what uses the item: a color the blocks that set it, a block the groups that hold it, a group the filters that use it. A filter is used by nothing.
    public IReadOnlyList<Guid> UsedBy(LibraryItemKindEnum kind, Guid id)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => [.. BlockList.Where(b => UsesColor(b, id)).Select(b => b.ID)],
            LibraryItemKindEnum.Block => [.. GroupList.Where(g => g.BlockIDList.Contains(id)).Select(g => g.ID)],
            LibraryItemKindEnum.Group => [.. FilterList.Where(f => f.Uses(id)).Select(f => f.ID)],
            LibraryItemKindEnum.Filter => [],
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem)
        };
    }

    private static bool UsesColor(FilterBlock block, Guid colorID) => block.RuleList.OfType<FilterRule<FilterColorRef?>>().Any(r => r.Value?.ColorID == colorID);

    #endregion -- Usage --

    #region -- With --

    // The color added to the list of its type, or replaced where it is (by ID, in any type).
    public Library WithColor(FilterColorTypeEnum type, FilterColor color)
    {
        IReadOnlyList<FilterColor> list = GetColorList(type);
        int index = list.ToImmutableList().FindIndex(x => x.ID == color.ID);

        if (index != -1)
        {
            return ReferenceEquals(list[index], color) ? this : WithColorList(type, list.Select(x => x.ID == color.ID ? color : x));
        }

        return WithColorList(type, [.. list, color]);
    }

    public Library WithColor(Guid colorID, Func<FilterColor, FilterColor> change)
    {
        foreach ((FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) in ColorCollection)
        {
            if (list.FirstOrDefault(x => x.ID == colorID) is not { } color) continue;

            FilterColor changed = change(color);

            return ReferenceEquals(changed, color) ? this : WithColorList(type, list.Select(x => ReferenceEquals(x, color) ? changed : x));
        }

        return this;
    }

    public Library WithColorList(FilterColorTypeEnum type, IEnumerable<FilterColor> colorList)
    {
        Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> collection = new(ColorCollection) { [type] = colorList.ToImmutableList() };

        return this with { ColorCollection = collection };
    }

    public Library WithBlock(FilterBlock block)
    {
        int index = BlockList.ToImmutableList().FindIndex(x => x.ID == block.ID);
        if (index == -1) return this with { BlockList = [.. BlockList, block] };

        return ReferenceEquals(BlockList[index], block) ? this : this with { BlockList = BlockList.ToImmutableList().SetItem(index, block) };
    }

    // This library when it has no such block, or the change leaves the block as it is.
    public Library WithBlock(Guid blockID, Func<FilterBlock, FilterBlock> change)
    {
        return TryGetBlock(blockID, out FilterBlock? block) ? WithBlock(change(block)) : this;
    }

    public Library WithGroup(LibraryGroup group)
    {
        int index = GroupList.ToImmutableList().FindIndex(x => x.ID == group.ID);
        if (index == -1) return this with { GroupList = [.. GroupList, group] };

        return ReferenceEquals(GroupList[index], group) ? this : this with { GroupList = GroupList.ToImmutableList().SetItem(index, group) };
    }

    public Library WithGroup(Guid groupID, Func<LibraryGroup, LibraryGroup> change)
    {
        return TryGetGroup(groupID, out LibraryGroup? group) ? WithGroup(change(group)) : this;
    }

    public Library WithFilter(Filter filter)
    {
        int index = FilterList.ToImmutableList().FindIndex(x => x.ID == filter.ID);
        if (index == -1) return this with { FilterList = [.. FilterList, filter] };

        return ReferenceEquals(FilterList[index], filter) ? this : this with { FilterList = FilterList.ToImmutableList().SetItem(index, filter) };
    }

    public Library WithFilter(Guid filterID, Func<Filter, Filter> change)
    {
        return TryGetFilter(filterID, out Filter? filter) ? WithFilter(change(filter)) : this;
    }

    #endregion -- With --

    public LibraryClosureResult ClosureOf(LibraryItemKindEnum kind, Guid id) => LibraryClosure.Of(this, kind, id);

    // The export added to the library. What the library has already (the same ID) is left as it is, so merging twice, or a file the user made from this library, changes nothing.
    public Library Merge(LibraryExport export)
    {
        Library library = this;

        foreach (FilterColorExport colorExport in export.ColorList)
        {
            if (!library.TryGetColor(colorExport.Color.ID, out _)) library = library.WithColor(colorExport.Type, colorExport.Color);
        }

        foreach (FilterBlock block in export.BlockList)
        {
            if (!library.TryGetBlock(block.ID, out _)) library = library.WithBlock(block);
        }

        foreach (LibraryGroup group in export.GroupList)
        {
            if (!library.TryGetGroup(group.ID, out _)) library = library.WithGroup(group);
        }

        if (export.Filter is not null && !library.TryGetFilter(export.Filter.ID, out _)) library = library.WithFilter(export.Filter);

        return library;
    }

    #region -- Links --

    public Library WithLink(LibraryLink link)
    {
        int index = LinkList.ToImmutableList().FindIndex(x => x.ID == link.ID);
        if (index == -1) return this with { LinkList = [.. LinkList, link] };

        return ReferenceEquals(LinkList[index], link) ? this : this with { LinkList = LinkList.ToImmutableList().SetItem(index, link) };
    }

    public Library WithoutLink(Guid linkID) => LinkList.Any(x => x.ID == linkID) ? this with { LinkList = [.. LinkList.Where(x => x.ID != linkID)] } : this;

    // The link the item was published or subscribed with. An item below a root has none of its own.
    public LibraryLink? LinkOfRoot(LibraryItemKindEnum kind, Guid id) => LinkList.FirstOrDefault(x => x.RootKind == kind && x.RootID == id);

    // Held by a subscription and by nothing that lets it be edited.
    public bool IsReadOnly(LibraryItemKindEnum kind, Guid id)
    {
        bool isHeld = false;
        foreach (LibraryLink link in LinkList.Where(x => x.Holds(kind, id)))
        {
            if (link.Role != PublicationRoleEnum.Subscriber) return false;
            isHeld = true;
        }

        return isHeld;
    }

    #endregion -- Links --

    #region -- Without, and the trash --

    // Deleting is always allowed. A color is cleared from the blocks that set it, a block removed from its groups, a group from its filters. The trash keeps where they were.
    public Library WithoutColor(Guid colorID)
    {
        if (IsReadOnly(LibraryItemKindEnum.Color, colorID)) return this;

        foreach ((FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) in ColorCollection)
        {
            if (list.FirstOrDefault(x => x.ID == colorID) is not { } color) continue;

            List<TrashLink> linkList = [];
            List<FilterBlock> blockList = [];

            foreach (FilterBlock block in BlockList)
            {
                List<FilterRule> ruleList = [.. block.RuleList.Where(r => r is FilterRule<FilterColorRef?> { Value: { } value } && value.ColorID == colorID)];
                if (ruleList.Count == 0)
                {
                    blockList.Add(block);
                    continue;
                }

                foreach (FilterRule rule in ruleList) linkList.Add(new() { OwnerID = block.ID, Index = block.RuleList.ToImmutableList().IndexOf(rule), Rule = rule });
                blockList.Add(block with { RuleList = [.. block.RuleList.Except(ruleList)] });
            }

            TrashEntry entry = new() { Kind = LibraryItemKindEnum.Color, ColorType = type, Color = color, Index = list.ToImmutableList().IndexOf(color), LinkList = linkList };

            return WithColorList(type, list.Where(x => x.ID != colorID)) with { BlockList = blockList, TrashList = [.. TrashList, entry] };
        }

        return this;
    }

    public Library WithoutBlock(Guid blockID)
    {
        if (IsReadOnly(LibraryItemKindEnum.Block, blockID) || !TryGetBlock(blockID, out FilterBlock? block)) return this;

        List<TrashLink> linkList = [];
        List<LibraryGroup> groupList = [];

        foreach (LibraryGroup group in GroupList)
        {
            int index = group.BlockIDList.ToImmutableList().IndexOf(blockID);
            if (index != -1) linkList.Add(new() { OwnerID = group.ID, Index = index });
            groupList.Add(group.WithBlockRemoved(blockID));
        }

        TrashEntry entry = new() { Kind = LibraryItemKindEnum.Block, Block = block, Index = BlockList.ToImmutableList().IndexOf(block), LinkList = linkList };

        return this with { BlockList = [.. BlockList.Where(x => x.ID != blockID)], GroupList = groupList, TrashList = [.. TrashList, entry] };
    }

    public Library WithoutGroup(Guid groupID)
    {
        if (IsReadOnly(LibraryItemKindEnum.Group, groupID) || !TryGetGroup(groupID, out LibraryGroup? group)) return this;

        List<TrashLink> linkList = [];
        List<Filter> filterList = [];

        foreach (Filter filter in FilterList)
        {
            int index = filter.GroupRefList.ToImmutableList().FindIndex(x => x.GroupID == groupID);
            if (index != -1) linkList.Add(new() { OwnerID = filter.ID, Index = index, GroupRef = filter.GroupRefList[index] });
            filterList.Add(filter.WithGroupRemoved(groupID));
        }

        TrashEntry entry = new() { Kind = LibraryItemKindEnum.Group, Group = group, Index = GroupList.ToImmutableList().IndexOf(group), LinkList = linkList };

        return this with { GroupList = [.. GroupList.Where(x => x.ID != groupID)], FilterList = filterList, TrashList = [.. TrashList, entry] };
    }

    public Library WithoutFilter(Guid filterID)
    {
        if (IsReadOnly(LibraryItemKindEnum.Filter, filterID) || !TryGetFilter(filterID, out Filter? filter)) return this;

        TrashEntry entry = new() { Kind = LibraryItemKindEnum.Filter, Filter = filter, Index = FilterList.ToImmutableList().IndexOf(filter) };

        return this with { FilterList = [.. FilterList.Where(x => x.ID != filterID)], TrashList = [.. TrashList, entry] };
    }

    // The item of the entry back in its list, and back in every place that held it and still exists. This library when there is no such entry, or the ID is taken again.
    public Library Restore(Guid entryID)
    {
        TrashEntry? entry = TrashList.FirstOrDefault(x => x.ID == entryID);
        if (entry is null) return this;

        Library library = this with { TrashList = [.. TrashList.Where(x => x.ID != entryID)] };

        if (Contains(entry.Kind, entry.ItemID)) return library;

        return entry.Kind switch
        {
            LibraryItemKindEnum.Color => library.RestoreColor(entry),
            LibraryItemKindEnum.Block => library.RestoreBlock(entry),
            LibraryItemKindEnum.Group => library.RestoreGroup(entry),
            LibraryItemKindEnum.Filter => library with { FilterList = Inserted(library.FilterList, entry.Filter!, entry.Index) },
            LibraryItemKindEnum.Link => throw new InvalidOperationException("A link never goes to the trash."),
            _ => throw new InvalidOperationException($"{entry.Kind} is not a kind of library item.")
        };
    }

    private Library RestoreColor(TrashEntry entry)
    {
        Library library = WithColorList(entry.ColorType, Inserted(GetColorList(entry.ColorType), entry.Color!, entry.Index));

        foreach (TrashLink link in entry.LinkList)
        {
            library = library.WithBlock(link.OwnerID, block => block.RuleList.Any(r => r.ID == link.Rule!.ID) ? block : block with { RuleList = Inserted(block.RuleList, link.Rule!, link.Index) });
        }

        return library;
    }

    private Library RestoreBlock(TrashEntry entry)
    {
        Library library = this with { BlockList = Inserted(BlockList, entry.Block!, entry.Index) };

        foreach (TrashLink link in entry.LinkList) library = library.WithGroup(link.OwnerID, group => group.WithBlockAdded(entry.Block!.ID, link.Index));

        return library;
    }

    private Library RestoreGroup(TrashEntry entry)
    {
        Library library = this with { GroupList = Inserted(GroupList, entry.Group!, entry.Index) };

        foreach (TrashLink link in entry.LinkList) library = library.WithFilter(link.OwnerID, filter => filter.WithGroupRefAdded(link.GroupRef!, link.Index));

        return library;
    }

    public Library WithTrashEmptied() => TrashList.Count == 0 ? this : this with { TrashList = [] };

    // The entry dropped for good: its item is not coming back. This library when there is no such entry.
    public Library WithoutTrashEntry(Guid entryID) => TrashList.Any(x => x.ID == entryID) ? this with { TrashList = [.. TrashList.Where(x => x.ID != entryID)] } : this;

    // The entries that come back with this one: what the item needs and the library does not hold, because it is in the trash too. A block needs the colors of its rules, a group its blocks, a filter its groups, and so on down. The deepest first, so each comes back after what it needs, and the entry itself last. Empty when there is no such entry.
    public IReadOnlyList<TrashEntry> RestoreSetOf(Guid entryID)
    {
        TrashEntry? entry = TrashList.FirstOrDefault(x => x.ID == entryID);
        if (entry is null) return [];

        List<TrashEntry> set = [];
        CollectRestoreSet(entry, set);

        return set;
    }

    // This library with the entry back, and what it needs from the trash.
    public Library RestoreWithNeeds(Guid entryID)
    {
        IReadOnlyList<TrashEntry> set = RestoreSetOf(entryID);

        return set.Aggregate(this, (library, entry) => library.Restore(entry.ID));
    }

    private void CollectRestoreSet(TrashEntry entry, List<TrashEntry> set)
    {
        // An entry already in the set is on the way or done: a loop in what needs what (a hand-edited file) ends here.
        if (set.Contains(entry)) return;

        foreach (TrashEntry need in NeedsOf(entry)) CollectRestoreSet(need, set);

        if (!set.Contains(entry)) set.Add(entry);
    }

    // The entries of the trash that the item of the entry needs and the library does not hold.
    private IEnumerable<TrashEntry> NeedsOf(TrashEntry entry)
    {
        return entry.Kind switch
        {
            LibraryItemKindEnum.Color => [],
            LibraryItemKindEnum.Block => TrashedEntries(LibraryItemKindEnum.Color, entry.Block!.RuleList.OfType<FilterRule<FilterColorRef?>>().Select(x => x.Value?.ColorID).OfType<Guid>()),
            LibraryItemKindEnum.Group => TrashedEntries(LibraryItemKindEnum.Block, entry.Group!.BlockIDList),
            LibraryItemKindEnum.Filter => TrashedEntries(LibraryItemKindEnum.Group, entry.Filter!.GroupRefList.Select(x => x.GroupID)),
            LibraryItemKindEnum.Link => throw new InvalidOperationException("A link never goes to the trash."),
            _ => throw new InvalidOperationException($"{entry.Kind} is not a kind of library item.")
        };
    }

    // The newest entry of each ID that is in the trash and not in the library.
    private IEnumerable<TrashEntry> TrashedEntries(LibraryItemKindEnum kind, IEnumerable<Guid> idList)
    {
        foreach (Guid id in idList.Distinct())
        {
            if (Contains(kind, id)) continue;
            if (TrashList.LastOrDefault(x => x.Kind == kind && x.ItemID == id) is { } trashed) yield return trashed;
        }
    }

    private static ImmutableList<T> Inserted<T>(IReadOnlyList<T> list, T item, int index)
    {
        ImmutableList<T> result = list.ToImmutableList();

        return result.Insert(Math.Clamp(index, 0, result.Count), item);
    }

    #endregion -- Without, and the trash --

    // A dictionary of its own that cannot be written to. The types are in the order the first color of each came in, which is the order the compiled filter lists them; a type with no color may be missing.
    private sealed class Colors : ReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>
    {
        private Colors(Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> map) : base(map) { }

        public static Colors Of(IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>? source)
        {
            if (source is Colors colors) return colors;

            Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> map = source?.ToDictionary(x => x.Key, IReadOnlyList<FilterColor> (x) => x.Value?.ToImmutableList() ?? ImmutableList<FilterColor>.Empty) ?? [];

            return new(map);
        }
    }
}
