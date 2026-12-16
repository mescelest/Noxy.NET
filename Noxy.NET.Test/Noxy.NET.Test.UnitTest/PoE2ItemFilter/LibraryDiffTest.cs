using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What an update would change, item by item.
public class LibraryDiffTest
{
    private static readonly FilterColor Red = new() { Name = "Red" };
    private static readonly FilterColor Blue = new() { Name = "Blue", Red = 0, Green = 0 };
    private static readonly FilterRule Size = new FilterRule<FilterFontSize> { Keyword = FilterKeywordEnum.SetFontSize, Value = new(32) };
    private static readonly FilterBlock First = new() { Name = "First", RuleList = [Size] };
    private static readonly FilterBlock Second = new() { Name = "Second" };
    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [First.ID, Second.ID] };
    private static readonly Filter Filter = new() { Name = "F", GroupRefList = [new() { GroupID = Group.ID }] };

    private static LibraryExport Export(params FilterBlock[] blockList) => new() { BlockList = [.. blockList] };

    [Fact]
    public void SameContent_GivesNothing()
    {
        Assert.Empty(LibraryDiff.Between(Export(First), Export(First with { })));
    }

    [Fact]
    public void ChangedRule_IsOneRemovedAndOneAddedLine()
    {
        FilterBlock changed = First with { RuleList = [(FilterRule<FilterFontSize>)Size with { Value = new(45) }] };

        LibraryDiffEntry entry = Assert.Single(LibraryDiff.Between(Export(First), Export(changed)));

        Assert.Equal((DiffChangeEnum.Changed, "First"), (entry.Change, entry.Name));
        Assert.Equal([new(DiffChangeEnum.Removed, "SetFontSize 32"), new(DiffChangeEnum.Added, "SetFontSize 45")], entry.LineList);
    }

    [Fact]
    public void ColorRule_NamesTheColor()
    {
        LibraryExport before = new() { BlockList = [Second.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID)], ColorList = [new(FilterColorTypeEnum.Text, Red)] };
        LibraryExport after = new() { BlockList = [before.BlockList[0].WithColorRef(FilterKeywordEnum.SetTextColor, Blue.ID)], ColorList = [new(FilterColorTypeEnum.Text, Blue)] };

        LibraryDiffEntry block = LibraryDiff.Between(before, after).Single(x => x.Key.Kind == LibraryItemKindEnum.Block);

        Assert.Equal([new(DiffChangeEnum.Removed, "SetTextColor Red"), new(DiffChangeEnum.Added, "SetTextColor Blue")], block.LineList);
    }

    [Fact]
    public void AddedAndRemovedItems_AreListed()
    {
        IReadOnlyList<LibraryDiffEntry> list = LibraryDiff.Between(Export(First), Export(Second));

        Assert.Equal([("First", DiffChangeEnum.Removed), ("Second", DiffChangeEnum.Added)], list.Select(x => (x.Name, x.Change)).OrderBy(x => x.Name, StringComparer.Ordinal));
    }

    [Fact]
    public void GroupOrder_IsReportedAsMoved()
    {
        LibraryExport before = new() { BlockList = [First, Second], GroupList = [Group] };
        LibraryExport after = before with { GroupList = [Group with { BlockIDList = [Second.ID, First.ID] }] };

        LibraryDiffEntry entry = Assert.Single(LibraryDiff.Between(before, after));

        Assert.Equal([new(DiffChangeEnum.Changed, "Moved: Second")], entry.LineList);
    }

    [Fact]
    public void FilterSwitch_IsReported()
    {
        LibraryExport before = new() { GroupList = [Group], Filter = Filter };
        LibraryExport after = before with { Filter = Filter.WithGroupEnabled(Group.ID, false) };

        LibraryDiffEntry entry = Assert.Single(LibraryDiff.Between(before, after));

        Assert.Equal([new(DiffChangeEnum.Changed, "G: off")], entry.LineList);
    }
}
