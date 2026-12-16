using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

// What turns one package into another, as the user reads it: the filter first, then groups, blocks and colors.
public static class LibraryDiff
{
    public static IReadOnlyList<LibraryDiffEntry> Between(LibraryExport before, LibraryExport after)
    {
        return
        [
            .. Entries(LibraryItemKindEnum.Filter, ListOf(before.Filter), ListOf(after.Filter), x => x.ID, x => x.Name, (x, y) => FilterLines(x, y, before, after)),
            .. Entries(LibraryItemKindEnum.Group, before.GroupList, after.GroupList, x => x.ID, x => x.Name, (x, y) => GroupLines(x, y, before, after)),
            .. Entries(LibraryItemKindEnum.Block, before.BlockList, after.BlockList, x => x.ID, x => x.Name, (x, y) => BlockLines(x, y, before, after)),
            .. Entries(LibraryItemKindEnum.Color, before.ColorList, after.ColorList, x => x.Color.ID, x => x.Color.Name, ColorLines)
        ];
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

        List<string> oldRuleList = [.. before.RuleList.Select(x => RuleText(x, beforeExport))];
        List<string> newRuleList = [.. after.RuleList.Select(x => RuleText(x, afterExport))];
        int count = lineList.Count;
        AddDifference(lineList, oldRuleList, newRuleList);
        if (lineList.Count == count && !oldRuleList.SequenceEqual(newRuleList)) lineList.Add(new(DiffChangeEnum.Changed, DomainTexts.RulesReordered));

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

    // A rule as its line in the filter, with the color's name where it holds the color's ID.
    private static string RuleText(FilterRule rule, LibraryExport export)
    {
        if (rule is not FilterRule<FilterColorRef?> colorRule) return rule.ToFilterLine();

        string name = export.ColorList.FirstOrDefault(x => x.Color.ID == colorRule.Value?.ColorID)?.Color.Name ?? "none";

        return $"{rule.Keyword} {name}";
    }
}
