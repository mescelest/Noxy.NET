using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// Puts together what was changed here and elsewhere since the library was last seen, item by item. What does not go together is asked.
public class LibraryMerger(LibraryItemCodec codec)
{
    public MergeResult Merge(IReadOnlyList<LibraryItem> before, IReadOnlyList<LibraryItem> mine, IReadOnlyList<LibraryItem> theirs,
        IReadOnlyDictionary<MergeStamp, MergeChoiceEnum>? answers = null)
    {
        Run run = new(codec, Live(before), Live(mine), Live(theirs), answers);
        run.SettleSubscriptions();
        foreach (LibraryItemKey key in run.Before.Keys.Union(run.Mine.Keys).Union(run.Theirs.Keys).ToList()) run.Settle(key);
        run.KeepWhatMineUses();
        run.SettleWhatIsUsed();
        if (run.ConflictList.Count == 0) run.TakeOutWhatIsGone();

        return new([.. run.Result.Values], run.ConflictList);
    }

    private static Dictionary<LibraryItemKey, LibraryItem> Live(IReadOnlyList<LibraryItem> itemList)
    {
        return itemList.Where(x => !x.IsDeleted).ToDictionary(x => new LibraryItemKey(x.Kind, x.ItemID));
    }

    // One merge of one set of three.
    private sealed class Run(
        LibraryItemCodec codec,
        Dictionary<LibraryItemKey, LibraryItem> before,
        Dictionary<LibraryItemKey, LibraryItem> mine,
        Dictionary<LibraryItemKey, LibraryItem> theirs,
        IReadOnlyDictionary<MergeStamp, MergeChoiceEnum>? answers)
    {
        private readonly HashSet<LibraryItemKey> _asked = [];

        // Items of a subscription that both sides took a version of: the later version's item, and the other one's.
        private readonly Dictionary<LibraryItemKey, (LibraryItem? Later, LibraryItem? Other)> _subscribed = [];
        private LibraryExport? _names;

        public Dictionary<LibraryItemKey, LibraryItem> Before => before;
        public Dictionary<LibraryItemKey, LibraryItem> Mine => mine;
        public Dictionary<LibraryItemKey, LibraryItem> Theirs => theirs;
        public Dictionary<LibraryItemKey, LibraryItem> Result { get; } = [];
        public List<MergeConflict> ConflictList { get; } = [];

        // A subscription's items are not the user's to change, so two versions of it are never mixed: the later one is taken whole.
        public void SettleSubscriptions()
        {
            foreach (LibraryItemKey key in mine.Keys.Where(x => x.Kind == LibraryItemKindEnum.Link).ToList())
            {
                LibraryItem m = mine[key];
                if (!theirs.TryGetValue(key, out LibraryItem? t) || m.Json == t.Json) continue;

                string? b = before.GetValueOrDefault(key)?.Json;
                if (m.Json == b || t.Json == b) continue;

                LibraryLink mineLink = One(m).LinkList[0];
                LibraryLink theirsLink = One(t).LinkList[0];
                bool isMineLater = mineLink.Version > theirsLink.Version;
                if ((isMineLater ? mineLink : theirsLink).Role != PublicationRoleEnum.Subscriber) continue;

                foreach (LibraryItemKey held in mineLink.ItemList.Concat(theirsLink.ItemList).Distinct())
                {
                    LibraryItem? here = mine.GetValueOrDefault(held);
                    LibraryItem? there = theirs.GetValueOrDefault(held);
                    _subscribed[held] = isMineLater ? (here, there) : (there, here);
                }
            }
        }

        // What the later version no longer has stays while something of the user's own uses it.
        public void KeepWhatMineUses()
        {
            bool isMore = true;
            while (isMore)
            {
                List<LibraryItemKey> usedList = [.. Result.Where(x => !_subscribed.ContainsKey(x.Key)).SelectMany(x => UsesOf(x.Value))];
                usedList.AddRange(Result.Where(x => _subscribed.TryGetValue(x.Key, out var pair) && pair.Later is null).SelectMany(x => UsesOf(x.Value)));

                List<LibraryItemKey> missingList = [.. usedList.Distinct().Where(x => !Result.ContainsKey(x) && _subscribed.TryGetValue(x, out var pair) && pair.Other is not null)];
                foreach (LibraryItemKey key in missingList) Result[key] = _subscribed[key].Other!;
                isMore = missingList.Count > 0;
            }
        }

        public void Settle(LibraryItemKey key)
        {
            if (_subscribed.TryGetValue(key, out (LibraryItem? Later, LibraryItem? Other) pair))
            {
                Put(key, pair.Later);
                _asked.Add(key);
                return;
            }

            LibraryItem? b = before.GetValueOrDefault(key);
            LibraryItem? m = mine.GetValueOrDefault(key);
            LibraryItem? t = theirs.GetValueOrDefault(key);

            if (m?.Json == t?.Json) Put(key, m);
            else if (m?.Json == b?.Json) Put(key, t);
            else if (t?.Json == b?.Json) Put(key, m);
            else if (key.Kind == LibraryItemKindEnum.Link) Put(key, LaterLink(m, t));
            else if (b is not null && m is not null && t is not null && Entries(key, b, m, t) is { } merged) Put(key, merged);
            else Ask(key, m, t);
        }

        // One side deleted an item that something uses after the merge: the other side began to use it. That is asked too, and keeping it may ask about what it uses in turn.
        public void SettleWhatIsUsed()
        {
            Dictionary<LibraryItemKey, SortedSet<string>> usedBy = [];
            bool isMore = true;
            while (isMore)
            {
                isMore = false;
                foreach ((LibraryItem item, LibraryItemKey key) in UsesOfTheDeleted().ToList())
                {
                    if (!usedBy.TryGetValue(key, out SortedSet<string>? nameSet)) usedBy[key] = nameSet = [];
                    nameSet.Add(NameOf(item));

                    if (_asked.Contains(key)) continue;

                    Ask(key, mine.GetValueOrDefault(key), theirs.GetValueOrDefault(key));
                    isMore = true;
                }
            }

            for (int i = 0; i < ConflictList.Count; i++)
            {
                if (usedBy.TryGetValue(ConflictList[i].Stamp.Key, out SortedSet<string>? nameSet)) ConflictList[i] = ConflictList[i] with { UsedByList = [.. nameSet] };
            }
        }

        // What the user deleted after all leaves the lists and rules that still name it. What named nothing before the merge is left as it is.
        public void TakeOutWhatIsGone()
        {
            foreach ((LibraryItemKey key, LibraryItem item) in Result.ToList())
            {
                List<LibraryItemKey> goneList = [.. UsesOf(item).Where(IsDeletedByOne)];
                if (goneList.Count > 0) Result[key] = Without(item, [.. goneList.Select(x => x.ID)]);
            }
        }

        // What is in the merge, and what is waiting for an answer and has begun to use something.
        private IEnumerable<(LibraryItem Item, LibraryItemKey Used)> UsesOfTheDeleted()
        {
            foreach (LibraryItem item in Result.Values)
            {
                foreach (LibraryItemKey used in UsesOf(item).Where(IsDeletedByOne)) yield return (item, used);
            }

            foreach (MergeConflict conflict in ConflictList.ToList())
            {
                LibraryItemKey key = conflict.Stamp.Key;
                HashSet<LibraryItemKey> usedBefore = before.TryGetValue(key, out LibraryItem? old) ? [.. UsesOf(old)] : [];

                foreach (LibraryItem item in new[] { mine.GetValueOrDefault(key), theirs.GetValueOrDefault(key) }.OfType<LibraryItem>())
                {
                    foreach (LibraryItemKey used in UsesOf(item).Where(x => !usedBefore.Contains(x) && IsDeletedByOne(x))) yield return (item, used);
                }
            }
        }

        private bool IsDeletedByOne(LibraryItemKey key) => !Result.ContainsKey(key) && before.ContainsKey(key) && (mine.ContainsKey(key) || theirs.ContainsKey(key));

        private IEnumerable<LibraryItemKey> UsesOf(LibraryItem item)
        {
            return item.Kind switch
            {
                LibraryItemKindEnum.Group => One(item).GroupList[0].BlockIDList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Block, x)),
                LibraryItemKindEnum.Filter => One(item).FilterList[0].GroupRefList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Group, x.GroupID)),
                LibraryItemKindEnum.Block => One(item).BlockList[0].RuleList.OfType<FilterRule<FilterColorRef?>>()
                    .Select(x => x.Value).OfType<FilterColorRef>().Select(x => new LibraryItemKey(LibraryItemKindEnum.Color, x.ColorID)),
                LibraryItemKindEnum.Color or LibraryItemKindEnum.Link => [],
                _ => throw new InvalidOperationException($"{item.Kind} is not a kind of library item.")
            };
        }

        private LibraryItem Without(LibraryItem item, HashSet<Guid> goneSet)
        {
            Library library = One(item);
            Library without = item.Kind switch
            {
                LibraryItemKindEnum.Group => new Library().WithGroup(library.GroupList[0] with { BlockIDList = [.. library.GroupList[0].BlockIDList.Where(x => !goneSet.Contains(x))] }),
                LibraryItemKindEnum.Filter => new Library().WithFilter(library.FilterList[0] with { GroupRefList = [.. library.FilterList[0].GroupRefList.Where(x => !goneSet.Contains(x.GroupID))] }),
                LibraryItemKindEnum.Block => new Library().WithBlock(library.BlockList[0] with
                {
                    RuleList = [.. library.BlockList[0].RuleList.Where(x => x is not FilterRule<FilterColorRef?> { Value: { } value } || !goneSet.Contains(value.ColorID))]
                }),
                LibraryItemKindEnum.Color or LibraryItemKindEnum.Link => throw new InvalidOperationException($"{item.Kind} uses nothing."),
                _ => throw new InvalidOperationException($"{item.Kind} is not a kind of library item.")
            };

            return codec.ToItems(without)[0];
        }

        private void Put(LibraryItemKey key, LibraryItem? item)
        {
            if (item is not null) Result[key] = item;
        }

        // Never asked: an unsubscribe or unpublished link beats a change, else the later version counts.
        private LibraryItem? LaterLink(LibraryItem? m, LibraryItem? t)
        {
            if (m is null || t is null) return null;

            return One(m).LinkList[0].Version > One(t).LinkList[0].Version ? m : t;
        }

        // A group or a filter, entry by entry. Null when that cannot be done, and for the other kinds.
        private LibraryItem? Entries(LibraryItemKey key, LibraryItem b, LibraryItem m, LibraryItem t)
        {
            Library? merged = key.Kind switch
            {
                LibraryItemKindEnum.Group => LibraryEntryMerge.Group(One(b).GroupList[0], One(m).GroupList[0], One(t).GroupList[0]) is { } group ? new Library().WithGroup(group) : null,
                LibraryItemKindEnum.Filter => LibraryEntryMerge.Filter(One(b).FilterList[0], One(m).FilterList[0], One(t).FilterList[0]) is { } filter ? new Library().WithFilter(filter) : null,
                LibraryItemKindEnum.Color or LibraryItemKindEnum.Block => null,
                LibraryItemKindEnum.Link => throw new InvalidOperationException("A link has no entries to merge."),
                _ => throw new InvalidOperationException($"{key.Kind} is not a kind of library item.")
            };

            return merged is null ? null : codec.ToItems(merged)[0];
        }

        private void Ask(LibraryItemKey key, LibraryItem? m, LibraryItem? t)
        {
            _asked.Add(key);
            MergeStamp stamp = new(key, m?.Json, t?.Json);
            if (answers is not null && answers.TryGetValue(stamp, out MergeChoiceEnum choice))
            {
                switch (choice)
                {
                    case MergeChoiceEnum.Mine:
                        Put(key, m);
                        break;
                    case MergeChoiceEnum.Theirs:
                        Put(key, t);
                        break;
                    case MergeChoiceEnum.Both:
                        Put(key, t);
                        LibraryItem copy = CopyOf(m ?? throw new InvalidOperationException("There is nothing here to keep beside theirs."));
                        Result[new(copy.Kind, copy.ItemID)] = copy;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(choice), choice, null);
                }

                return;
            }

            ConflictList.Add(ConflictOf(stamp, m, t));
        }

        private MergeConflict ConflictOf(MergeStamp stamp, LibraryItem? m, LibraryItem? t)
        {
            LibraryItem? b = before.GetValueOrDefault(stamp.Key);
            MergeConflictEnum reason = m is null ? MergeConflictEnum.DeletedHere : t is null ? MergeConflictEnum.DeletedThere : MergeConflictEnum.BothChanged;

            // With nothing they both started from, what is here is shown against theirs.
            IReadOnlyList<LibraryDiffEntry> mineList = Between(b ?? t, m);
            IReadOnlyList<LibraryDiffEntry> theirsList = b is null ? [] : Between(b, t);

            return new(stamp, reason, NameOf((m ?? t)!), m is not null && t is not null, mineList, theirsList, []);
        }

        private IReadOnlyList<LibraryDiffEntry> Between(LibraryItem? from, LibraryItem? to) => LibraryDiff.Between(ExportOf(from), ExportOf(to), Names());

        // Everything on any side, so that what an item points at can be called by its name.
        private LibraryExport Names() => _names ??= ExportOf(codec.FromItems([.. before.Values, .. mine.Values, .. theirs.Values]));

        private LibraryExport ExportOf(LibraryItem? item) => item is null ? new() : ExportOf(One(item));

        private static LibraryExport ExportOf(Library library)
        {
            return new()
            {
                ColorList = [.. library.ColorCollection.SelectMany(pair => pair.Value.Select(color => new FilterColorExport(pair.Key, color)))],
                BlockList = [.. library.BlockList],
                GroupList = [.. library.GroupList],
                Filter = library.FilterList.Count > 0 ? library.FilterList[0] : null
            };
        }

        private Library One(LibraryItem item) => codec.FromItems([item]);

        private string NameOf(LibraryItem item)
        {
            Library library = One(item);

            return item.Kind switch
            {
                LibraryItemKindEnum.Color => library.AllColors.First().Name,
                LibraryItemKindEnum.Block => library.BlockList[0].Name,
                LibraryItemKindEnum.Group => library.GroupList[0].Name,
                LibraryItemKindEnum.Filter => library.FilterList[0].Name,
                LibraryItemKindEnum.Link => throw new InvalidOperationException("A link has no name."),
                _ => throw new InvalidOperationException($"{item.Kind} is not a kind of library item.")
            };
        }

        // The item under a new ID and a name that tells it from the one it was copied from.
        private LibraryItem CopyOf(LibraryItem item)
        {
            Library library = One(item);
            Guid id = Guid.CreateVersion7();
            string Suffixed(string name) => string.Format(StorageTexts.Copy, name);

            Library copy = item.Kind switch
            {
                LibraryItemKindEnum.Color => library.ColorCollection.SelectMany(pair => pair.Value.Select(x => new Library().WithColor(pair.Key, x with { ID = id, Name = Suffixed(x.Name) }))).First(),
                LibraryItemKindEnum.Block => new Library().WithBlock(library.BlockList[0] with { ID = id, Name = Suffixed(library.BlockList[0].Name) }),
                LibraryItemKindEnum.Group => new Library().WithGroup(library.GroupList[0] with { ID = id, Name = Suffixed(library.GroupList[0].Name) }),
                LibraryItemKindEnum.Filter => new Library().WithFilter(library.FilterList[0] with { ID = id, Name = Suffixed(library.FilterList[0].Name) }),
                LibraryItemKindEnum.Link => throw new InvalidOperationException("A link is never copied."),
                _ => throw new InvalidOperationException($"{item.Kind} is not a kind of library item.")
            };

            return codec.ToItems(copy)[0];
        }
    }
}
