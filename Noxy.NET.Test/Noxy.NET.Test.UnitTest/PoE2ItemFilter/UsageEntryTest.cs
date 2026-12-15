using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the popover of "Used in N" lists: what uses an item, by name, and where each one is edited.
public class UsageEntryTest
{
    private static readonly FilterBlock BlockA = new() { Name = "Block A" };
    private static readonly FilterBlock BlockB = new() { Name = string.Empty };
    private static readonly LibraryGroup GroupA = new() { Name = "Group A", BlockIDList = [BlockA.ID, BlockB.ID] };
    private static readonly LibraryGroup GroupB = new() { Name = string.Empty, BlockIDList = [BlockA.ID] };
    private static readonly Filter FilterOne = new() { Name = "Filter one", GroupRefList = [new() { GroupID = GroupA.ID }] };
    private static readonly LibraryState State = new() { Library = new Library().WithBlock(BlockA).WithBlock(BlockB).WithGroup(GroupA).WithGroup(GroupB).WithFilter(FilterOne) };

    [Fact]
    public void SelectUsage_OfABlock_ListsTheGroupsThatHoldIt_ByName_InTheOrderOfTheLibrary()
    {
        IReadOnlyList<UsageEntry> list = LibrarySelectors.SelectUsage(LibraryItemKindEnum.Block, BlockA.ID)(State);

        Assert.Equal([new UsageEntry(GroupA.ID, LibraryItemKindEnum.Group, "Group A"), new UsageEntry(GroupB.ID, LibraryItemKindEnum.Group, "Unnamed group")], list);
    }

    [Fact]
    public void SelectUsage_OfAGroup_ListsTheFilters_AndOfNothingUsed_IsEmpty()
    {
        Assert.Equal([new UsageEntry(FilterOne.ID, LibraryItemKindEnum.Filter, "Filter one")], LibrarySelectors.SelectUsage(LibraryItemKindEnum.Group, GroupA.ID)(State));
        Assert.Empty(LibrarySelectors.SelectUsage(LibraryItemKindEnum.Group, GroupB.ID)(State));
        Assert.Empty(LibrarySelectors.SelectUsage(LibraryItemKindEnum.Block, Guid.NewGuid())(State));
    }

    [Fact]
    public void SelectUsage_OfAColor_ListsTheBlocksThatSetIt()
    {
        FilterColor color = new() { Name = "Red" };
        FilterBlock painted = BlockA.WithColorRef(FilterKeywordEnum.SetTextColor, color.ID);
        LibraryState state = State.WithLibrary(State.Library.WithColor(FilterColorTypeEnum.Text, color).WithBlock(painted));

        Assert.Equal([new UsageEntry(painted.ID, LibraryItemKindEnum.Block, "Block A")], LibrarySelectors.SelectUsage(LibraryItemKindEnum.Color, color.ID)(state));
        Assert.Empty(LibrarySelectors.SelectUsage(LibraryItemKindEnum.Color, color.ID)(State));
    }

    [Fact]
    public void SelectUsage_OfSeveralItems_ListsEachUserOnce_AndCountsThem()
    {
        List<Guid> idList = [BlockB.ID, BlockA.ID];

        Assert.Equal([GroupA.ID, GroupB.ID], LibrarySelectors.SelectUsage(LibraryItemKindEnum.Block, idList)(State).Select(x => x.ID));
        Assert.Equal(2, LibrarySelectors.SelectUsageCount(LibraryItemKindEnum.Block, idList)(State));
        Assert.Equal(1, LibrarySelectors.SelectUsageCount(LibraryItemKindEnum.Block, [BlockB.ID])(State));
        Assert.Equal(0, LibrarySelectors.SelectUsageCount(LibraryItemKindEnum.Block, [])(State));
    }

    [Fact]
    public void SelectItemName_OfEachKind_IsTheNameOfTheItem_AndOfWhatIsNotThere_IsEmpty()
    {
        Assert.Equal("Block A", LibrarySelectors.SelectItemName(LibraryItemKindEnum.Block, BlockA.ID)(State));
        Assert.Equal("Group A", LibrarySelectors.SelectItemName(LibraryItemKindEnum.Group, GroupA.ID)(State));
        Assert.Equal("Filter one", LibrarySelectors.SelectItemName(LibraryItemKindEnum.Filter, FilterOne.ID)(State));
        FilterColor color = new() { Name = "Red" };
        Assert.Equal("Red", LibrarySelectors.SelectItemName(LibraryItemKindEnum.Color, color.ID)(State.WithLibrary(State.Library.WithColor(FilterColorTypeEnum.Text, color))));
        Assert.Equal(string.Empty, LibrarySelectors.SelectItemName(LibraryItemKindEnum.Block, Guid.NewGuid())(State));
        Assert.Throws<ArgumentOutOfRangeException>(() => LibrarySelectors.SelectItemName((LibraryItemKindEnum)99, Guid.NewGuid()));
    }

    [Fact]
    public void SelectUsage_ChangesWhenTheNameOfAnUserDoes_AndNotForAnEditElsewhere()
    {
        LibraryState renamed = State.WithLibrary(State.Library.WithGroup(GroupA.ID, g => g with { Name = "Renamed" }));
        LibraryState elsewhere = State.WithLibrary(State.Library.WithBlock(BlockB.ID, b => b with { Name = "Other" }));
        Func<LibraryState, IReadOnlyList<UsageEntry>> select = LibrarySelectors.SelectUsage(LibraryItemKindEnum.Block, BlockA.ID);

        Assert.False(LibrarySelectors.IsSameUsage(select(State), select(renamed)));
        Assert.True(LibrarySelectors.IsSameUsage(select(State), select(elsewhere)));
    }

    [Fact]
    public void Href_OfABlockAndAGroup_IsWhereItIsEdited_AndOfAFilter_IsNone()
    {
        Assert.Equal(FilterLocation.GroupPath(GroupA.ID, true), new UsageEntry(GroupA.ID, LibraryItemKindEnum.Group, "x").Href);
        Assert.Equal(FilterLocation.BlockPath(null, BlockA.ID, true), new UsageEntry(BlockA.ID, LibraryItemKindEnum.Block, "x").Href);
        Assert.Null(new UsageEntry(FilterOne.ID, LibraryItemKindEnum.Filter, "x").Href);
    }

    [Fact]
    public void Href_OfAColor_Throws_BecauseNothingIsUsedByAColor()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UsageEntry(Guid.NewGuid(), LibraryItemKindEnum.Color, "x").Href);
    }
}
