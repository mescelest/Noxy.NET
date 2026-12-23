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

    [Fact]
    public void Contents_ListsEveryItemWithWhatIsInIt()
    {
        LibraryExport export = SubscribedSample.Sample.ClosureOf(LibraryItemKindEnum.Filter, SubscribedSample.TakenFilter.ID).Export;

        IReadOnlyList<LibraryDiffEntry> list = LibraryDiff.Contents(export);

        Assert.All(list, x => Assert.Equal(DiffChangeEnum.Added, x.Change));
        Assert.Equal(["Taken filter", "Taken group", "Other taken group", "Taken", "Second", "Red"], list.Select(x => x.Name));
        Assert.Equal(["Taken group", "Other taken group"], list[0].LineList.Select(x => x.Text));
        Assert.Equal(["Taken", "Second"], list[1].LineList.Select(x => x.Text));
        Assert.Contains(list[3].LineList, x => x.Text == "SetTextColor Red");
        Assert.Equal([SubscribedSample.Red.ToHex()], list[5].LineList.Select(x => x.Text));
    }

    [Fact]
    public void Between_ARulePointedAtAnotherColorOfTheSameName_IsShown()
    {
        FilterColor first = new() { Name = "Gold", Red = 1 }, second = new() { Name = "Gold", Red = 2 };
        FilterBlock block = new FilterBlock { Name = "B" }.WithColorRef(FilterKeywordEnum.SetTextColor, first.ID);
        List<FilterColorExport> colorList = [new(FilterColorTypeEnum.Text, first), new(FilterColorTypeEnum.Text, second)];
        LibraryExport before = new() { ColorList = colorList, BlockList = [block] };
        LibraryExport after = new() { ColorList = colorList, BlockList = [block.WithColorRef(FilterKeywordEnum.SetTextColor, second.ID)] };

        LibraryDiffEntry entry = Assert.Single(LibraryDiff.Between(before, after));

        Assert.Equal([$"SetTextColor Gold ({first.ToHex()})", $"SetTextColor Gold ({second.ToHex()})"], entry.LineList.Select(x => x.Text));
    }

    [Fact]
    public void Between_AColorThePackageDoesNotHave_IsNotTakenForNoColor()
    {
        FilterColor gold = new() { Name = "Gold" };
        FilterBlock block = new FilterBlock { Name = "B", RuleList = [new FilterRule<FilterColorRef?> { Keyword = FilterKeywordEnum.SetTextColor, Value = null }] };
        LibraryExport before = new() { BlockList = [block.WithColorRef(FilterKeywordEnum.SetTextColor, gold.ID)] };
        LibraryExport after = new() { BlockList = [block] };
        LibraryExport names = new() { ColorList = [new(FilterColorTypeEnum.Text, gold)] };

        LibraryDiffEntry entry = Assert.Single(LibraryDiff.Between(before, after, names));

        Assert.Equal(["SetTextColor Gold", "SetTextColor none"], entry.LineList.Select(x => x.Text));
        Assert.Single(LibraryDiff.Between(before, after));
    }
}
