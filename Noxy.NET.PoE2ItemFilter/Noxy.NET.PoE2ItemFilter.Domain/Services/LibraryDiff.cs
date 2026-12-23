using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

// What turns one package into another, as the user reads it: the filter first, then groups, blocks and colors.
public static class LibraryDiff
{
    // Names holds what the two point at without carrying it, so that it can be called by its name.
    public static IReadOnlyList<LibraryDiffEntry> Between(LibraryExport before, LibraryExport after, LibraryExport? names = null)
    {
        LibraryExport beforeNames = names is null ? before : WithNames(before, names);
        LibraryExport afterNames = names is null ? after : WithNames(after, names);

        return
        [
            .. Entries(LibraryItemKindEnum.Filter, ListOf(before.Filter), ListOf(after.Filter), x => x.ID, x => x.Name, (x, y) => FilterLines(x, y, beforeNames, afterNames)),
            .. Entries(LibraryItemKindEnum.Group, before.GroupList, after.GroupList, x => x.ID, x => x.Name, (x, y) => GroupLines(x, y, beforeNames, afterNames)),
            .. Entries(LibraryItemKindEnum.Block, before.BlockList, after.BlockList, x => x.ID, x => x.Name, (x, y) => BlockLines(x, y, beforeNames, afterNames)),
            .. Entries(LibraryItemKindEnum.Color, before.ColorList, after.ColorList, x => x.Color.ID, x => x.Color.Name, ColorLines)
        ];
    }

    // Everything in one package, each item with what is in it, for looking at a publication before taking it.
    public static IReadOnlyList<LibraryDiffEntry> Contents(LibraryExport export)
    {
        return
        [
            .. ListOf(export.Filter).Select(x => Content(LibraryItemKindEnum.Filter, x.ID, x.Name, [.. FilterLines(x with { GroupRefList = [] }, x, export, export), .. SwitchedOffLines(x, export)])),
            .. export.GroupList.Select(x => Content(LibraryItemKindEnum.Group, x.ID, x.Name, GroupLines(x with { BlockIDList = [] }, x, export, export))),
            .. export.BlockList.Select(x => Content(LibraryItemKindEnum.Block, x.ID, x.Name, [.. HiddenLines(x), .. BlockLines(x with { RuleList = [], ClassList = [], BaseTypeList = [] }, x, export, export)])),
            .. export.ColorList.Select(x => Content(LibraryItemKindEnum.Color, x.Color.ID, x.Color.Name, [new(DiffChangeEnum.Added, x.Color.ToHex())]))
        ];
    }

    private static LibraryDiffEntry Content(LibraryItemKindEnum kind, Guid id, string name, IReadOnlyList<LibraryDiffLine> lineList) => new(new(kind, id), name, DiffChangeEnum.Added, lineList);

    private static IEnumerable<LibraryDiffLine> HiddenLines(FilterBlock block) => block.IsShow ? [] : [new(DiffChangeEnum.Added, DomainTexts.HidesItems)];

    private static IEnumerable<LibraryDiffLine> SwitchedOffLines(Filter filter, LibraryExport export)
    {
        return filter.GroupRefList.Where(x => !x.IsEnabled)
            .Select(x => new LibraryDiffLine(DiffChangeEnum.Added, $"{export.GroupList.FirstOrDefault(y => y.ID == x.GroupID)?.Name ?? DomainTexts.AGroup}: {DomainTexts.Off}"));
    }

    // The export with the others' items behind its own, which the lines only look names up in.
    private static LibraryExport WithNames(LibraryExport export, LibraryExport names)
    {
        return new()
        {
            ColorList = [.. export.ColorList, .. names.ColorList],
            BlockList = [.. export.BlockList, .. names.BlockList],
            GroupList = [.. export.GroupList, .. names.GroupList]
        };
    }

    private static IReadOnlyList<Filter> ListOf(Filter? filter) => filter is null ? [] : [filter];

    private static IEnumerable<LibraryDiffEntry> Entries<T>(LibraryItemKindEnum kind, IReadOnlyList<T> before, IReadOnlyList<T> after, Func<T, Guid> idOf, Func<T, string> nameOf, Func<T, T, List<LibraryDiffLine>> linesOf)
    {
        Dictionary<Guid, T> old = before.ToDictionary(idOf);
        HashSet<Guid> kept = [.. after.Select(idOf)];

        foreach (T item in before.Where(x => !kept.Contains(idOf(x)))) yield return new(new(kind, idOf(item)), nameOf(item), DiffChangeEnum.Removed, []);

        foreach (T item in after)
        {
            if (!old.TryGetValue(idOf(item), out T? previous))
            {
                yield return new(new(kind, idOf(item)), nameOf(item), DiffChangeEnum.Added, []);
                continue;
            }

            List<LibraryDiffLine> lineList = linesOf(previous, item);
            if (lineList.Count > 0) yield return new(new(kind, idOf(item)), nameOf(item), DiffChangeEnum.Changed, lineList);
        }
    }

    private static List<LibraryDiffLine> ColorLines(FilterColorExport before, FilterColorExport after)
    {
        List<LibraryDiffLine> lineList = [];
        AddRename(lineList, before.Color.Name, after.Color.Name);
        if (!before.Color.ValueEquals(after.Color)) lineList.Add(new(DiffChangeEnum.Changed, $"{before.Color.ToHex()} → {after.Color.ToHex()}"));

        return lineList;
    }

    private static List<LibraryDiffLine> BlockLines(FilterBlock before, FilterBlock after, LibraryExport beforeExport, LibraryExport afterExport)
    {
        List<LibraryDiffLine> lineList = [];
        AddRename(lineList, before.Name, after.Name);
        if (before.IsShow != after.IsShow) lineList.Add(new(DiffChangeEnum.Changed, after.IsShow ? DomainTexts.HideShow : DomainTexts.ShowHide));

        // Told apart by what they say, not by what they are called: two colors can have one name.
        List<(string Key, FilterRule Rule)> oldRuleList = [.. before.RuleList.Select(x => (KeyOf(x), x))];
        List<(string Key, FilterRule Rule)> newRuleList = [.. after.RuleList.Select(x => (KeyOf(x), x))];
        List<(string Key, FilterRule Rule)> removedList = [.. oldRuleList.Where(x => newRuleList.All(y => y.Key != x.Key))];
        List<(string Key, FilterRule Rule)> addedList = [.. newRuleList.Where(x => oldRuleList.All(y => y.Key != x.Key))];
        HashSet<string> sameTextSet = [.. removedList.Select(x => RuleText(x.Rule, beforeExport)).Intersect(addedList.Select(x => RuleText(x.Rule, afterExport)))];

        int count = lineList.Count;
        lineList.AddRange(removedList.Select(x => new LibraryDiffLine(DiffChangeEnum.Removed, ToldApart(x.Rule, beforeExport, sameTextSet))));
        lineList.AddRange(addedList.Select(x => new LibraryDiffLine(DiffChangeEnum.Added, ToldApart(x.Rule, afterExport, sameTextSet))));
        if (lineList.Count == count && !oldRuleList.Select(x => x.Key).SequenceEqual(newRuleList.Select(x => x.Key))) lineList.Add(new(DiffChangeEnum.Changed, DomainTexts.RulesReordered));

        AddDifference(lineList, [.. before.ClassList.Select(x => string.Format(DomainTexts.Class, x))], [.. after.ClassList.Select(x => string.Format(DomainTexts.Class, x))]);
        AddDifference(lineList, [.. before.BaseTypeList.Select(x => string.Format(DomainTexts.BaseType, x.Name))], [.. after.BaseTypeList.Select(x => string.Format(DomainTexts.BaseType, x.Name))]);

        return lineList;
    }

    private static List<LibraryDiffLine> GroupLines(LibraryGroup before, LibraryGroup after, LibraryExport beforeExport, LibraryExport afterExport)
    {
        List<LibraryDiffLine> lineList = [];
        AddRename(lineList, before.Name, after.Name);
        AddListLines(lineList, before.BlockIDList, after.BlockIDList, id => afterExport.BlockList.Concat(beforeExport.BlockList).FirstOrDefault(x => x.ID == id)?.Name ?? DomainTexts.ABlock);

        return lineList;
    }

    private static List<LibraryDiffLine> FilterLines(Filter before, Filter after, LibraryExport beforeExport, LibraryExport afterExport)
    {
        string NameOfGroup(Guid id) => afterExport.GroupList.Concat(beforeExport.GroupList).FirstOrDefault(x => x.ID == id)?.Name ?? DomainTexts.AGroup;

        List<LibraryDiffLine> lineList = [];
        AddRename(lineList, before.Name, after.Name);
        AddListLines(lineList, [.. before.GroupRefList.Select(x => x.GroupID)], [.. after.GroupRefList.Select(x => x.GroupID)], NameOfGroup);

        foreach (FilterGroupRef groupRef in after.GroupRefList)
        {
            FilterGroupRef? previous = before.GroupRefList.FirstOrDefault(x => x.GroupID == groupRef.GroupID);
            if (previous is not null && previous.IsEnabled != groupRef.IsEnabled) lineList.Add(new(DiffChangeEnum.Changed, $"{NameOfGroup(groupRef.GroupID)}: {(groupRef.IsEnabled ? DomainTexts.On : DomainTexts.Off)}"));
        }

        return lineList;
    }

    private static void AddRename(List<LibraryDiffLine> lineList, string before, string after)
    {
        if (before != after) lineList.Add(new(DiffChangeEnum.Changed, string.Format(DomainTexts.Name, before, after)));
    }

    private static void AddDifference(List<LibraryDiffLine> lineList, List<string> before, List<string> after)
    {
        lineList.AddRange(before.Except(after).Select(x => new LibraryDiffLine(DiffChangeEnum.Removed, x)));
        lineList.AddRange(after.Except(before).Select(x => new LibraryDiffLine(DiffChangeEnum.Added, x)));
    }

    // Entries added, removed, and moved among those that stayed. The fewest moves that explain the new order are named.
    private static void AddListLines(List<LibraryDiffLine> lineList, IReadOnlyList<Guid> before, IReadOnlyList<Guid> after, Func<Guid, string> nameOf)
    {
        lineList.AddRange(before.Except(after).Select(x => new LibraryDiffLine(DiffChangeEnum.Removed, nameOf(x))));
        lineList.AddRange(after.Except(before).Select(x => new LibraryDiffLine(DiffChangeEnum.Added, nameOf(x))));

        List<Guid> old = [.. before.Where(after.Contains)];
        List<Guid> current = [.. after.Where(before.Contains)];
        for (int i = 0; i < current.Count; i++)
        {
            if (old[i] == current[i]) continue;

            lineList.Add(new(DiffChangeEnum.Changed, string.Format(DomainTexts.Moved, nameOf(current[i]))));
            old.Remove(current[i]);
            old.Insert(i, current[i]);
        }
    }

    private static string KeyOf(FilterRule rule) => rule is FilterRule<FilterColorRef?> colorRule ? $"{rule.Keyword} {colorRule.Value?.ColorID}" : rule.ToFilterLine();

    // With the color's value where its name alone would read the same before and after.
    private static string ToldApart(FilterRule rule, LibraryExport export, IReadOnlySet<string> sameTextSet)
    {
        string text = RuleText(rule, export);
        if (!sameTextSet.Contains(text) || rule is not FilterRule<FilterColorRef?> colorRule) return text;

        return export.ColorList.FirstOrDefault(x => x.Color.ID == colorRule.Value?.ColorID) is { } color ? $"{text} ({color.Color.ToHex()})" : text;
    }

    // A rule as its line in the filter, with the color's name where it holds the color's ID.
    private static string RuleText(FilterRule rule, LibraryExport export)
    {
        if (rule is not FilterRule<FilterColorRef?> colorRule) return rule.ToFilterLine();

        string name = export.ColorList.FirstOrDefault(x => x.Color.ID == colorRule.Value?.ColorID)?.Color.Name ?? "none";

        return $"{rule.Keyword} {name}";
    }
}
