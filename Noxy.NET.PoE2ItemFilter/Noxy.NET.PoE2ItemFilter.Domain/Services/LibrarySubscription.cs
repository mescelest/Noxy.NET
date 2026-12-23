using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

// Taking a publication into the library, keeping it up to date, making it your own, and giving it up. What the user has as their own is never overwritten.
// These change read-only items, so their result does not go through LibraryGuard.
public static class LibrarySubscription
{
    public static SubscribeResult Subscribe(Library library, PublishedPackage package, string hash)
    {
        if (!package.HasRoot || library.LinkList.Any(x => x.PublicationID == package.PublicationID)) return new(library, []);

        // A root the user can edit is their own: there is nothing to subscribe to.
        LibraryItemKey root = new(package.RootKind, package.RootID);
        if (library.Contains(root.Kind, root.ID) && !library.IsReadOnly(root.Kind, root.ID)) return new(library, []);

        (Library filled, List<LibraryItemKey> takenList, List<LibraryItemKey> keptList) = Take(library, package, null);

        LibraryLink link = new()
        {
            PublicationID = package.PublicationID,
            Role = PublicationRoleEnum.Subscriber,
            Version = package.Version,
            VersionTime = package.TimePublished,
            RootKind = package.RootKind,
            RootID = package.RootID,
            ItemList = takenList,
            Hash = hash
        };

        return new(filled.WithLink(link), keptList);
    }

    // The subscription brought to the version of the package. The library as it is when the link is no subscription, or the package is not of it.
    public static Library Update(Library library, Guid linkID, PublishedPackage package, string hash)
    {
        LibraryLink? link = library.LinkList.FirstOrDefault(x => x.ID == linkID);
        if (link is not { Role: PublicationRoleEnum.Subscriber }) return library;
        if (link.PublicationID != package.PublicationID || link.RootKind != package.RootKind || link.RootID != package.RootID || !package.HasRoot) return library;

        (Library filled, List<LibraryItemKey> takenList, _) = Take(library, package, linkID);
        LibraryLink updated = link with { Version = package.Version, VersionTime = package.TimePublished, ItemList = takenList, Hash = hash };
        Library linked = filled.WithLink(updated);

        HashSet<LibraryItemKey> inPackage = [.. package.Keys];
        IEnumerable<LibraryItemKey> gone = link.ItemList.Where(x => !inPackage.Contains(x) && !IsHeld(linked, x));

        return Without(linked, Unused(linked, gone));
    }

    // The subscription made the user's own: copies under new IDs, which the user's items use from now on. Nothing of where it came from stays.
    public static ForkResult Fork(Library library, Guid linkID)
    {
        LibraryLink? link = library.LinkList.FirstOrDefault(x => x.ID == linkID);
        if (link is not { Role: PublicationRoleEnum.Subscriber }) return new(library, link?.RootID ?? Guid.Empty);

        List<LibraryItemKey> originalList = [.. link.ItemList.Where(x => library.Contains(x.Kind, x.ID) && library.IsReadOnly(x.Kind, x.ID))];
        Dictionary<Guid, Guid> idMap = originalList.ToDictionary(x => x.ID, _ => Guid.CreateVersion7());
        List<LibraryItemKey> editableList = [.. AllKeys(library).Where(x => !library.IsReadOnly(x.Kind, x.ID))];

        Library result = library.WithoutLink(linkID);
        foreach (LibraryItemKey key in originalList) result = WithCopy(result, result, key, idMap);
        foreach (LibraryItemKey key in editableList) result = Repointed(result, key, idMap);

        result = Without(result, originalList.Where(x => !IsHeld(result, x)).ToHashSet());

        return new(result, idMap.GetValueOrDefault(link.RootID, link.RootID));
    }

    // The package taken as the user's own: every item under a new ID, and nothing of where it came from. What the library holds already is left as it is.
    public static ForkResult AddCopy(Library library, PublishedPackage package)
    {
        if (!package.HasRoot) return new(library, Guid.Empty);

        Library source = new();
        foreach (LibraryItemKey key in package.Keys) source = With(source, package.Export, key);

        Dictionary<Guid, Guid> idMap = package.Keys.ToDictionary(x => x.ID, _ => Guid.CreateVersion7());
        Library result = library;
        foreach (LibraryItemKey key in package.Keys) result = WithCopy(source, result, key, idMap);

        return new(result, idMap[package.RootID]);
    }

    // The subscription given up, with its items that nothing else holds or uses.
    public static Library Remove(Library library, Guid linkID)
    {
        LibraryLink? link = library.LinkList.FirstOrDefault(x => x.ID == linkID);
        if (link is not { Role: PublicationRoleEnum.Subscriber }) return library;

        Library result = library.WithoutLink(linkID);

        return Without(result, Unused(result, link.ItemList.Where(x => !IsHeld(result, x))));
    }

    // The subscription that forking the item goes through: its own when it was subscribed by itself, or else one of what it came with. Null when it is not subscribed.
    public static LibraryLink? LinkToFork(Library library, LibraryItemKindEnum kind, Guid id)
    {
        List<LibraryLink> holderList = [.. library.LinkList.Where(x => x.Role == PublicationRoleEnum.Subscriber && x.Holds(kind, id))];

        return holderList.FirstOrDefault(x => x.RootKind == kind && x.RootID == id) ?? holderList.FirstOrDefault();
    }

    // The one item of the kind that a fork added: the copy of a forked root. Null when there is not exactly one.
    public static Guid? CopyIn(Library before, Library after, LibraryItemKindEnum kind)
    {
        List<Guid> addedList = [.. AllKeys(after).Where(x => x.Kind == kind && !before.Contains(x.Kind, x.ID)).Select(x => x.ID)];

        return addedList.Count == 1 ? addedList[0] : null;
    }

    // A copy of the source's item under its new ID, added to the library and pointing at the copies of what it uses.
    private static Library WithCopy(Library source, Library library, LibraryItemKey key, IReadOnlyDictionary<Guid, Guid> idMap)
    {
        Guid id = idMap[key.ID];

        switch (key.Kind)
        {
            case LibraryItemKindEnum.Color:
                (FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) = source.ColorCollection.First(x => x.Value.Any(y => y.ID == key.ID));
                return library.WithColor(type, list.First(x => x.ID == key.ID) with { ID = id });
            case LibraryItemKindEnum.Block:
                return source.TryGetBlock(key.ID, out FilterBlock? block) ? library.WithBlock(Repointed(block.CopyWithNewIDs(), idMap) with { ID = id }) : library;
            case LibraryItemKindEnum.Group:
                return source.TryGetGroup(key.ID, out LibraryGroup? group) ? library.WithGroup(Repointed(group, idMap) with { ID = id }) : library;
            case LibraryItemKindEnum.Filter:
                return source.TryGetFilter(key.ID, out Filter? filter) ? library.WithFilter(Repointed(filter, idMap) with { ID = id }) : library;
            case LibraryItemKindEnum.Link:
                throw new InvalidOperationException("A link holds no links.");
            default:
                throw new InvalidOperationException($"{key.Kind} is not a kind of library item.");
        }
    }

    // The item where it is, pointing at the copies.
    private static Library Repointed(Library library, LibraryItemKey key, IReadOnlyDictionary<Guid, Guid> idMap)
    {
        return key.Kind switch
        {
            LibraryItemKindEnum.Color => library,
            LibraryItemKindEnum.Block => library.WithBlock(key.ID, x => Repointed(x, idMap)),
            LibraryItemKindEnum.Group => library.WithGroup(key.ID, x => Repointed(x, idMap)),
            LibraryItemKindEnum.Filter => library.WithFilter(key.ID, x => Repointed(x, idMap)),
            LibraryItemKindEnum.Link => throw new InvalidOperationException("A link points at nothing to repoint."),
            _ => throw new InvalidOperationException($"{key.Kind} is not a kind of library item.")
        };
    }

    private static FilterBlock Repointed(FilterBlock block, IReadOnlyDictionary<Guid, Guid> idMap)
    {
        foreach (FilterRule<FilterColorRef?> rule in block.RuleList.OfType<FilterRule<FilterColorRef?>>().ToList())
        {
            if (rule.Value is { } value && idMap.TryGetValue(value.ColorID, out Guid colorID)) block = block.WithColorRef(rule.Keyword, colorID);
        }

        return block;
    }

    private static LibraryGroup Repointed(LibraryGroup group, IReadOnlyDictionary<Guid, Guid> idMap)
    {
        return group.BlockIDList.Any(idMap.ContainsKey) ? group with { BlockIDList = [.. group.BlockIDList.Select(x => idMap.GetValueOrDefault(x, x))] } : group;
    }

    private static Filter Repointed(Filter filter, IReadOnlyDictionary<Guid, Guid> idMap)
    {
        return filter.GroupRefList.Any(x => idMap.ContainsKey(x.GroupID)) ? filter with { GroupRefList = [.. filter.GroupRefList.Select(x => x with { GroupID = idMap.GetValueOrDefault(x.GroupID, x.GroupID) })] } : filter;
    }

    // The items of the package written to the library: which of them the subscription holds, and which stayed the user's own.
    private static (Library Library, List<LibraryItemKey> TakenList, List<LibraryItemKey> KeptList) Take(Library library, PublishedPackage package, Guid? ownLinkID)
    {
        List<LibraryItemKey> takenList = [];
        List<LibraryItemKey> keptList = [];
        Library result = library;

        foreach (LibraryItemKey key in package.Keys)
        {
            bool exists = library.Contains(key.Kind, key.ID);
            if (exists && !library.IsReadOnly(key.Kind, key.ID))
            {
                keptList.Add(key);
                continue;
            }

            takenList.Add(key);

            // Another subscription with a version published later has the say in the content.
            if (exists && library.LinkList.Any(x => x.ID != ownLinkID && x.Holds(key.Kind, key.ID) && x.VersionTime > package.TimePublished)) continue;

            result = With(result, package.Export, key);
        }

        return (result, takenList, keptList);
    }

    internal static Library With(Library library, LibraryExport export, LibraryItemKey key)
    {
        switch (key.Kind)
        {
            case LibraryItemKindEnum.Color:
                FilterColorExport color = export.ColorList.First(x => x.Color.ID == key.ID);
                return library.WithColor(color.Type, color.Color);
            case LibraryItemKindEnum.Block:
                return library.WithBlock(export.BlockList.First(x => x.ID == key.ID));
            case LibraryItemKindEnum.Group:
                return library.WithGroup(export.GroupList.First(x => x.ID == key.ID));
            case LibraryItemKindEnum.Filter:
                return library.WithFilter(export.Filter!);
            case LibraryItemKindEnum.Link:
                throw new InvalidOperationException("A package holds no links.");
            default:
                throw new InvalidOperationException($"{key.Kind} is not a kind of library item.");
        }
    }

    private static bool IsHeld(Library library, LibraryItemKey key) => library.LinkList.Any(x => x.Holds(key.Kind, key.ID));

    // Those of the candidates that nothing else in the library needs, at any depth.
    private static HashSet<LibraryItemKey> Unused(Library library, IEnumerable<LibraryItemKey> candidateList)
    {
        HashSet<LibraryItemKey> unused = [.. candidateList];
        Stack<LibraryItemKey> open = new(AllKeys(library).Where(x => !unused.Contains(x)));

        while (open.TryPop(out LibraryItemKey? key))
        {
            foreach (LibraryItemKey needed in NeedsOf(library, key))
            {
                if (unused.Remove(needed)) open.Push(needed);
            }
        }

        return unused;
    }

    private static IEnumerable<LibraryItemKey> AllKeys(Library library)
    {
        return
        [
            .. library.AllColors.Select(x => new LibraryItemKey(LibraryItemKindEnum.Color, x.ID)),
            .. library.BlockList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Block, x.ID)),
            .. library.GroupList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Group, x.ID)),
            .. library.FilterList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Filter, x.ID))
        ];
    }

    // What an item points at directly.
    private static IEnumerable<LibraryItemKey> NeedsOf(Library library, LibraryItemKey key)
    {
        switch (key.Kind)
        {
            case LibraryItemKindEnum.Color:
                return [];
            case LibraryItemKindEnum.Block:
                return library.TryGetBlock(key.ID, out FilterBlock? block)
                    ? block.RuleList.OfType<FilterRule<FilterColorRef?>>().Where(x => x.Value is not null).Select(x => new LibraryItemKey(LibraryItemKindEnum.Color, x.Value!.ColorID))
                    : [];
            case LibraryItemKindEnum.Group:
                return library.TryGetGroup(key.ID, out LibraryGroup? group) ? group.BlockIDList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Block, x)) : [];
            case LibraryItemKindEnum.Filter:
                return library.TryGetFilter(key.ID, out Filter? filter) ? filter.GroupRefList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Group, x.GroupID)) : [];
            case LibraryItemKindEnum.Link:
                throw new InvalidOperationException("A link is needed by nothing.");
            default:
                throw new InvalidOperationException($"{key.Kind} is not a kind of library item.");
        }
    }

    // The items taken out of their lists. Nothing goes to the trash: what was fetched can be fetched again.
    private static Library Without(Library library, IReadOnlySet<LibraryItemKey> keySet)
    {
        if (keySet.Count == 0) return library;

        bool IsKept(LibraryItemKindEnum kind, Guid id) => !keySet.Contains(new(kind, id));

        return library with
        {
            ColorCollection = library.ColorCollection.ToDictionary(x => x.Key, IReadOnlyList<FilterColor> (x) => [.. x.Value.Where(y => IsKept(LibraryItemKindEnum.Color, y.ID))]),
            BlockList = [.. library.BlockList.Where(x => IsKept(LibraryItemKindEnum.Block, x.ID))],
            GroupList = [.. library.GroupList.Where(x => IsKept(LibraryItemKindEnum.Group, x.ID))],
            FilterList = [.. library.FilterList.Where(x => IsKept(LibraryItemKindEnum.Filter, x.ID))]
        };
    }
}
