using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What an item needs, for export, publish and subscribe alike.
public class LibraryClosureTest
{
    private static readonly FilterColor Red = new() { Name = "Red" };
    private static readonly FilterColor Border = new() { Name = "Border" };
    private static readonly FilterColor Unused = new() { Name = "Unused" };

    private static readonly FilterBlock Both = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID).WithColorRef(FilterKeywordEnum.SetBorderColor, Border.ID);
    private static readonly FilterBlock OnlyRed = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID);

    private static readonly LibraryGroup One = new() { Name = "One", BlockIDList = [Both.ID, OnlyRed.ID] };
    private static readonly LibraryGroup Two = new() { Name = "Two", BlockIDList = [OnlyRed.ID] };
    private static readonly Filter Filter = new() { Name = "F", GroupRefList = [new() { GroupID = One.ID }, new() { GroupID = Two.ID }] };

    private static Library Sample() => new Library()
        .WithColor(FilterColorTypeEnum.Text, Red).WithColor(FilterColorTypeEnum.Border, Border).WithColor(FilterColorTypeEnum.Text, Unused)
        .WithBlock(Both).WithBlock(OnlyRed).WithGroup(One).WithGroup(Two).WithFilter(Filter);

    [Fact]
    public void Closure_OfAGroup_IsItsBlocksAndTheirColors_InDependencyOrder()
    {
        LibraryClosureResult result = Sample().ClosureOf(LibraryItemKindEnum.Group, One.ID);

        Assert.Empty(result.MissingList);
        Assert.Equal([Red.ID, Border.ID], result.Export.ColorList.Select(x => x.Color.ID));
        Assert.Equal([FilterColorTypeEnum.Text, FilterColorTypeEnum.Border], result.Export.ColorList.Select(x => x.Type));
        Assert.Equal([Both.ID, OnlyRed.ID], result.Export.BlockList.Select(x => x.ID));
        Assert.Equal([One.ID], result.Export.GroupList.Select(x => x.ID));
        Assert.Null(result.Export.Filter);
    }

    [Fact]
    public void Closure_OfAFilter_IsItsGroupsAndEverythingBelow()
    {
        LibraryClosureResult result = Sample().ClosureOf(LibraryItemKindEnum.Filter, Filter.ID);

        Assert.Equal(Filter.ID, result.Export.Filter!.ID);
        Assert.Equal([One.ID, Two.ID], result.Export.GroupList.Select(x => x.ID));
        Assert.Equal([Both.ID, OnlyRed.ID], result.Export.BlockList.Select(x => x.ID));
        Assert.DoesNotContain(result.Export.ColorList, x => x.Color.ID == Unused.ID);
    }

    [Fact]
    public void Closure_HasEachItemOnce()
    {
        LibraryClosureResult result = Sample().ClosureOf(LibraryItemKindEnum.Filter, Filter.ID);

        Assert.Equal(result.Export.BlockList.Count, result.Export.BlockList.Select(x => x.ID).Distinct().Count());
        Assert.Equal(result.Export.ColorList.Count, result.Export.ColorList.Select(x => x.Color.ID).Distinct().Count());
    }

    [Fact]
    public void Closure_OfAMissingItem_ReportsWhatIsMissing_AndStillReturnsTheRest()
    {
        Library library = Sample().WithoutBlock(Both.ID).WithoutColor(Red.ID);
        // A hand-edited file can name what the library does not have: the group still names the deleted block, a block the deleted color.
        Library broken = library.WithGroup(One with { BlockIDList = [Both.ID, OnlyRed.ID] }).WithBlock(OnlyRed.ID, b => b.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID));

        LibraryClosureResult result = broken.ClosureOf(LibraryItemKindEnum.Group, One.ID);

        LibraryClosureMissing missing = Assert.Single(result.MissingList, x => x.Kind == LibraryItemKindEnum.Block);
        Assert.Equal((Both.ID, One.ID), (missing.ID, missing.NeededByID));
        Assert.Equal([OnlyRed.ID], result.Export.BlockList.Select(x => x.ID));
        Assert.Contains(result.MissingList, x => x.Kind == LibraryItemKindEnum.Color && x.ID == Red.ID && x.NeededByID == OnlyRed.ID);

        Assert.Equal(LibraryItemKindEnum.Filter, Assert.Single(Sample().ClosureOf(LibraryItemKindEnum.Filter, Guid.NewGuid()).MissingList).Kind);
    }

    [Fact]
    public void Merge_SkipsItemsThatAreAlreadyThere()
    {
        Library library = Sample();
        LibraryExport export = library.ClosureOf(LibraryItemKindEnum.Filter, Filter.ID).Export;

        Library merged = library.Merge(export);
        Library changed = library.WithBlock(OnlyRed.ID, b => b with { Name = "Mine" }).Merge(export);

        Assert.Same(library, merged);
        Assert.Equal("Mine", changed.BlockList.Single(x => x.ID == OnlyRed.ID).Name);
    }

    [Fact]
    public void Merge_IntoAnEmptyLibrary_BringsEverythingAlong()
    {
        LibraryExport export = Sample().ClosureOf(LibraryItemKindEnum.Group, One.ID).Export;

        Library library = new Library().Merge(export);

        Assert.Equal(2, library.BlockList.Count);
        Assert.Equal(2, library.AllColors.Count());
        Assert.Equal(One.ID, Assert.Single(library.GroupList).ID);
        Assert.Empty(library.FilterList);
    }
}
