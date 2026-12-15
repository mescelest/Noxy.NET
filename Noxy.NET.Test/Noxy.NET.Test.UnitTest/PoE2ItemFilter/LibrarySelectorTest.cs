using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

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
