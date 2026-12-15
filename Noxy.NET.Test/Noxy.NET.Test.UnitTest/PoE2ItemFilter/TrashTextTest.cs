using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What a row of the trash says before the user restores: what comes back with the item, and what else comes back.
public class TrashTextTest
{
    private static readonly FilterColor Red = new() { Name = "Red" };
    private static readonly FilterBlock Loud = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID) with { Name = "Loud" };
    private static readonly FilterBlock Quiet = FilterBlock.Default with { Name = string.Empty };
    private static readonly LibraryGroup First = new() { Name = "First", BlockIDList = [Loud.ID, Quiet.ID] };
    private static readonly LibraryGroup Second = new() { Name = "Second", BlockIDList = [Loud.ID] };
    private static readonly Filter Early = new() { Name = "Early", GroupRefList = [new() { GroupID = First.ID }] };

    private static Library Sample() => new Library().WithColor(FilterColorTypeEnum.Text, Red).WithBlock(Loud).WithBlock(Quiet).WithGroup(First).WithGroup(Second).WithFilter(Early);

    [Theory]
    [InlineData(LibraryItemKindEnum.Color, 0, "Comes back to no block")]
    [InlineData(LibraryItemKindEnum.Color, 1, "1 block gets this color back")]
    [InlineData(LibraryItemKindEnum.Color, 3, "3 blocks get this color back")]
    [InlineData(LibraryItemKindEnum.Block, 0, "Comes back in no group")]
    [InlineData(LibraryItemKindEnum.Block, 1, "1 group uses this block again")]
    [InlineData(LibraryItemKindEnum.Block, 3, "3 groups use this block again")]
    [InlineData(LibraryItemKindEnum.Group, 0, "Comes back in no filter")]
    [InlineData(LibraryItemKindEnum.Group, 1, "1 filter uses this group again")]
    [InlineData(LibraryItemKindEnum.Group, 2, "2 filters use this group again")]
    [InlineData(LibraryItemKindEnum.Filter, 0, "Comes back as it was")]
    public void EffectOf_SaysWhatTheRestoreBringsBack(LibraryItemKindEnum kind, int count, string expected)
    {
        Assert.Equal(expected, TrashText.EffectOf(kind, count));
    }

    [Fact]
    public void EffectOf_AFilterWithPlaces_AndANegativeCount_AndNoKind_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TrashText.EffectOf(LibraryItemKindEnum.Filter, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => TrashText.EffectOf(LibraryItemKindEnum.Block, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => TrashText.EffectOf((LibraryItemKindEnum)99, 0));
    }

    [Fact]
    public void AlsoOf_NothingElse_IsNone()
    {
        Assert.Null(TrashText.AlsoOf([]));
    }

    [Fact]
    public void AlsoOf_OneTwoAndThree_NameThemAll_WithTheirKind()
    {
        TrashEntry red = Sample().WithoutColor(Red.ID).TrashList.Single();
        TrashEntry loud = Sample().WithoutBlock(Loud.ID).TrashList.Single();
        TrashEntry quiet = Sample().WithoutBlock(Quiet.ID).TrashList.Single();

        Assert.Equal("Also brings back Red (color).", TrashText.AlsoOf([red]));
        Assert.Equal("Also brings back Red (color) and Loud (block).", TrashText.AlsoOf([red, loud]));
        Assert.Equal("Also brings back Red (color), Loud (block) and unnamed (block).", TrashText.AlsoOf([red, loud, quiet]));
    }

    [Fact]
    public void AlsoOf_MoreThanThree_NamesThreeAndCountsTheRest()
    {
        TrashEntry red = Sample().WithoutColor(Red.ID).TrashList.Single();
        TrashEntry loud = Sample().WithoutBlock(Loud.ID).TrashList.Single();

        Assert.Equal("Also brings back Red (color), Loud (block), Red (color) and 2 more.", TrashText.AlsoOf([red, loud, red, loud, red]));
    }

    [Fact]
    public void Info_OfABlock_CountsOnlyThePlacesThatStillExist()
    {
        Library deleted = Sample().WithoutBlock(Loud.ID);
        TrashEntry entry = deleted.TrashList.Single();
        Assert.Equal(2, entry.LinkList.Count);

        Assert.Equal("2 groups use this block again", TrashRowInfo.Of(deleted, entry).Effect);
        Assert.Equal("1 group uses this block again", TrashRowInfo.Of(deleted.WithoutGroup(Second.ID), entry).Effect);
    }

    [Fact]
    public void Info_OfAColor_NamesTheKind_AndCountsTheBlocksThatGetItBack()
    {
        Library deleted = Sample().WithoutColor(Red.ID);

        TrashRowInfo info = TrashRowInfo.Of(deleted, deleted.TrashList.Single());

        Assert.Equal(LibraryItemKindEnum.Color, info.Kind);
        Assert.Equal("Red", info.Name);
        Assert.Equal("1 block gets this color back", info.Effect);
        Assert.Null(info.Also);
        Assert.Equal(0, info.AlsoCount);
    }

    [Fact]
    public void Info_OfABlockWhoseColorIsInTheTrashToo_SaysWhatElseComesBack()
    {
        Library deleted = Sample().WithoutBlock(Loud.ID).WithoutColor(Red.ID);
        TrashEntry loud = deleted.TrashList.Single(x => x.Kind == LibraryItemKindEnum.Block);

        TrashRowInfo info = TrashRowInfo.Of(deleted, loud);

        Assert.Equal("Also brings back Red (color).", info.Also);
        Assert.Equal(1, info.AlsoCount);
    }

    [Fact]
    public void Info_AnEmptyName_SaysUnnamed()
    {
        Library deleted = Sample().WithoutBlock(Quiet.ID);

        Assert.Equal("Unnamed block", TrashRowInfo.Of(deleted, deleted.TrashList.Single()).Name);
    }

    [Fact]
    public void SelectTrashRowList_IsNewestFirst_AndEqualWhenNothingInTheTrashChanged()
    {
        LibraryState state = new() { Library = Sample().WithoutBlock(Quiet.ID).WithoutColor(Red.ID) };
        state.WithLibrary(state.Library.WithGroup(First.ID, g => g with { Name = "Renamed" }));
        Func<LibraryState, IReadOnlyList<TrashRowInfo>> select = LibrarySelectors.SelectTrashRowList();

        Assert.Equal([LibraryItemKindEnum.Color, LibraryItemKindEnum.Block], select(state).Select(x => x.Kind));
        Assert.True(LibrarySelectors.IsSameTrashRowList(select(state), select(state)));
        Assert.False(LibrarySelectors.IsSameTrashRowList(select(state), select(state.WithLibrary(state.Library.WithTrashEmptied()))));
    }
}
