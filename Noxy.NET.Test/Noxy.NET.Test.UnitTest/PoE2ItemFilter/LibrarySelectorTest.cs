using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the screens read from the library. A selection that is not equal to the one before counts as changed, and redraws whoever shows it.
public class LibrarySelectorTest
{
    private static readonly FilterBlock BlockA = FilterBlock.Default;
    private static readonly LibraryGroup GroupA = new() { Name = "A", BlockIDList = [BlockA.ID] };
    private static readonly LibraryGroup GroupB = new() { Name = "B" };
    private static readonly Filter FilterOne = new() { Name = "F", GroupRefList = [new() { GroupID = GroupA.ID }, new() { GroupID = GroupB.ID }] };
    private static readonly LibraryState State = new LibraryState { Library = new Library().WithBlock(BlockA).WithGroup(GroupA).WithGroup(GroupB).WithFilter(FilterOne) } with { OpenFilterID = FilterOne.ID };

    [Fact]
    public void WhatIsNotInTheLibrary_IsNothing()
    {
        Assert.Null(LibrarySelectors.SelectGroup(Guid.NewGuid())(State));
        Assert.Null(LibrarySelectors.SelectBlock(Guid.NewGuid())(State));
        Assert.Null(LibrarySelectors.SelectOpenFilter()(State with { OpenFilterID = null }));
    }

    [Fact]
    public void WhatIsInTheLibrary_IsTheLibrarysOwnInstance()
    {
        Assert.Same(GroupA, LibrarySelectors.SelectGroup(GroupA.ID)(State)!.Group);
        Assert.Same(BlockA, LibrarySelectors.SelectBlock(BlockA.ID)(State));
        Assert.Same(BlockA, LibrarySelectors.SelectGroup(GroupA.ID)(State)!.BlockList[0]);
        Assert.Equal([GroupA.ID, GroupB.ID], LibrarySelectors.SelectOpenFilter()(State)!.GroupList.Select(x => x.ID));
    }

    [Fact]
    public void AnEditElsewhere_ChangesNoSelection()
    {
        LibraryState other = State.WithLibrary(State.Library.WithFilter(FilterOne.ID, f => f with { Name = "renamed" }));

        Assert.Equal(LibrarySelectors.SelectGroup(GroupA.ID)(State), LibrarySelectors.SelectGroup(GroupA.ID)(other));
        Assert.Same(LibrarySelectors.SelectBlock(BlockA.ID)(State), LibrarySelectors.SelectBlock(BlockA.ID)(other));
        Assert.Same(LibrarySelectors.SelectColorCollection()(State), LibrarySelectors.SelectColorCollection()(other));
        Assert.Same(LibrarySelectors.SelectColorList(FilterColorTypeEnum.Text)(State), LibrarySelectors.SelectColorList(FilterColorTypeEnum.Text)(other));
        Assert.True(LibrarySelectors.IsSameList(LibrarySelectors.SelectGroupIDList()(State), LibrarySelectors.SelectGroupIDList()(other)));
    }

    [Fact]
    public void AColorAndAFilterByID_AreTheLibrarysOwnInstances_OrNothing()
    {
        FilterColor color = new() { Name = "c" };
        LibraryState state = State.WithLibrary(State.Library.WithColor(FilterColorTypeEnum.Border, color));

        Assert.Same(color, LibrarySelectors.SelectColor(color.ID)(state));
        Assert.Null(LibrarySelectors.SelectColor(Guid.NewGuid())(state));
        Assert.Same(FilterOne, LibrarySelectors.SelectFilter(FilterOne.ID)(state));
        Assert.Null(LibrarySelectors.SelectFilter(Guid.NewGuid())(state));
        Assert.Equal(FilterOne.ID, LibrarySelectors.SelectOpenFilterID()(state));
        Assert.Null(LibrarySelectors.SelectOpenFilterID()(state with { OpenFilterID = null }));
    }

    [Fact]
    public void EditorNames_AreTheNamesOfTheFilterTheGroupAndTheBlock_OrNullForWhatIsNotThere()
    {
        Assert.Equal(new EditorNames("F", "A", null), LibrarySelectors.SelectEditorNames(GroupA.ID, null)(State));
        Assert.Equal(new EditorNames("F", null, BlockA.Name), LibrarySelectors.SelectEditorNames(null, BlockA.ID)(State));
        Assert.Equal(new EditorNames("F", null, null), LibrarySelectors.SelectEditorNames(Guid.NewGuid(), Guid.NewGuid())(State));
        Assert.Equal(new EditorNames(string.Empty, "A", null), LibrarySelectors.SelectEditorNames(GroupA.ID, null)(State with { OpenFilterID = null }));
    }

    [Fact]
    public void EditorNames_OnlyChangeForARename()
    {
        Func<LibraryState, EditorNames> select = LibrarySelectors.SelectEditorNames(GroupA.ID, BlockA.ID);
        LibraryState otherBlock = State.WithLibrary(State.Library.WithBlock(BlockA.ID, b => b with { IsShow = false }));
        LibraryState renamed = State.WithLibrary(State.Library.WithGroup(GroupA.ID, g => g with { Name = "A2" }));

        Assert.Equal(select(State), select(otherBlock));
        Assert.NotEqual(select(State), select(renamed));
    }

    [Fact]
    public void TheGroupsOfTheOpenFilter_WithTheirState_ChangeWhenOneIsSwitchedOff()
    {
        LibraryState off = State.WithLibrary(State.Library.WithFilter(FilterOne.ID, f => f.WithGroupEnabled(GroupB.ID, false)));

        Assert.True(LibrarySelectors.IsSameRefList(LibrarySelectors.SelectGroupRefList()(State), LibrarySelectors.SelectGroupRefList()(State)));
        Assert.False(LibrarySelectors.IsSameRefList(LibrarySelectors.SelectGroupRefList()(State), LibrarySelectors.SelectGroupRefList()(off)));
        Assert.Equal([true, false], LibrarySelectors.SelectGroupRefList()(off).Select(x => x.IsEnabled));
        Assert.Empty(LibrarySelectors.SelectGroupRefList()(State with { OpenFilterID = null }));
    }

    [Fact]
    public void TheListsOfTheLibrary_AreTheLibrarysOwnLists_SoAnEditOfAnotherKindChangesNone()
    {
        Assert.Same(State.Library.BlockList, LibrarySelectors.SelectBlockList()(State));
        Assert.Same(State.Library.GroupList, LibrarySelectors.SelectGroupList()(State));
        Assert.Same(State.Library.FilterList, LibrarySelectors.SelectFilterList()(State));

        LibraryState renamed = State.WithLibrary(State.Library.WithFilter(FilterOne.ID, f => f with { Name = "renamed" }));

        Assert.Same(LibrarySelectors.SelectBlockList()(State), LibrarySelectors.SelectBlockList()(renamed));
        Assert.Same(LibrarySelectors.SelectGroupList()(State), LibrarySelectors.SelectGroupList()(renamed));
        Assert.NotSame(LibrarySelectors.SelectFilterList()(State), LibrarySelectors.SelectFilterList()(renamed));
    }

    [Fact]
    public void AnEditOfABlock_ChangesTheSelectionOfItsGroup_AndNotOfAnother()
    {
        LibraryState edited = State.WithLibrary(State.Library.WithBlock(BlockA.ID, b => b with { Name = "x" }));

        Assert.NotEqual(LibrarySelectors.SelectGroup(GroupA.ID)(State), LibrarySelectors.SelectGroup(GroupA.ID)(edited));
        Assert.Equal(LibrarySelectors.SelectGroup(GroupB.ID)(State), LibrarySelectors.SelectGroup(GroupB.ID)(edited));
        Assert.NotEqual(LibrarySelectors.SelectOpenFilter()(State), LibrarySelectors.SelectOpenFilter()(edited));
    }

    [Fact]
    public void GroupIDList_InAnotherOrder_IsAnotherList()
    {
        LibraryState swapped = State.WithLibrary(State.Library.WithFilter(FilterOne with { GroupRefList = [FilterOne.GroupRefList[1], FilterOne.GroupRefList[0]] }));

        Assert.Equal([GroupB.ID, GroupA.ID], LibrarySelectors.SelectGroupIDList()(swapped));
        Assert.False(LibrarySelectors.IsSameList(LibrarySelectors.SelectGroupIDList()(State), LibrarySelectors.SelectGroupIDList()(swapped)));
    }
}
