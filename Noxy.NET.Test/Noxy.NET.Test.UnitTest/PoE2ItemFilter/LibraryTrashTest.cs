using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The trash: what comes back with an item that needs something that is in the trash too, and how one entry is dropped for good.
public class LibraryTrashTest
{
    private static readonly FilterColor Red = new() { Name = "Red" };
    private static readonly FilterBlock Loud = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID) with { Name = "Loud" };
    private static readonly FilterBlock Quiet = FilterBlock.Default with { Name = "Quiet" };
    private static readonly LibraryGroup Pair = new() { Name = "Pair", BlockIDList = [Loud.ID, Quiet.ID] };
    private static readonly Filter Mapping = new() { Name = "Mapping", GroupRefList = [new() { GroupID = Pair.ID }] };

    private static Library Sample() => new Library().WithColor(FilterColorTypeEnum.Text, Red).WithBlock(Loud).WithBlock(Quiet).WithGroup(Pair).WithFilter(Mapping);

    private static TrashEntry EntryOf(Library library, LibraryItemKindEnum kind, Guid id) => library.TrashList.Single(x => x.Kind == kind && x.ItemID == id);

    [Fact]
    public void RestoreSetOf_AnItemThatNeedsNothingInTheTrash_IsTheItemAlone()
    {
        Library deleted = Sample().WithoutBlock(Quiet.ID);
        TrashEntry entry = EntryOf(deleted, LibraryItemKindEnum.Block, Quiet.ID);

        Assert.Equal([entry.ID], deleted.RestoreSetOf(entry.ID).Select(x => x.ID));
    }

    [Fact]
    public void RestoreSetOf_ABlockWhoseColorIsInTheTrashToo_IsTheColorThenTheBlock()
    {
        // The block goes first, so it keeps its rule: the color that goes next has no block left to take the rule from.
        Library deleted = Sample().WithoutBlock(Loud.ID).WithoutColor(Red.ID);

        IReadOnlyList<TrashEntry> set = deleted.RestoreSetOf(EntryOf(deleted, LibraryItemKindEnum.Block, Loud.ID).ID);

        Assert.Equal([LibraryItemKindEnum.Color, LibraryItemKindEnum.Block], set.Select(x => x.Kind));
    }

    [Fact]
    public void RestoreSetOf_AGroupWhoseBlocksAreInTheTrashToo_IsTheBlocksThenTheGroup()
    {
        Library deleted = Sample().WithoutGroup(Pair.ID).WithoutBlock(Quiet.ID);

        IReadOnlyList<TrashEntry> set = deleted.RestoreSetOf(EntryOf(deleted, LibraryItemKindEnum.Group, Pair.ID).ID);

        Assert.Equal([Quiet.ID, Pair.ID], set.Select(x => x.ItemID));
    }

    [Fact]
    public void RestoreSetOf_AFilter_IsEverythingUnderItThatIsInTheTrash_TheDeepestFirst()
    {
        Library deleted = Sample().WithoutFilter(Mapping.ID).WithoutGroup(Pair.ID).WithoutBlock(Loud.ID).WithoutColor(Red.ID);

        IReadOnlyList<TrashEntry> set = deleted.RestoreSetOf(EntryOf(deleted, LibraryItemKindEnum.Filter, Mapping.ID).ID);

        Assert.Equal([LibraryItemKindEnum.Color, LibraryItemKindEnum.Block, LibraryItemKindEnum.Group, LibraryItemKindEnum.Filter], set.Select(x => x.Kind));
    }

    [Fact]
    public void RestoreSetOf_WhatTheItemNeedsAndTheLibraryHoldsAlready_IsNotInTheSet()
    {
        Library deleted = Sample().WithoutGroup(Pair.ID);

        Assert.Single(deleted.RestoreSetOf(EntryOf(deleted, LibraryItemKindEnum.Group, Pair.ID).ID));
    }

    [Fact]
    public void RestoreSetOf_AnEntryThatIsNotThere_IsEmpty()
    {
        Assert.Empty(Sample().RestoreSetOf(Guid.NewGuid()));
    }

    [Fact]
    public void RestoreWithNeeds_BringsBackTheItemAndWhatItNeeds()
    {
        Library deleted = Sample().WithoutGroup(Pair.ID).WithoutBlock(Quiet.ID).WithoutBlock(Loud.ID);

        Library restored = deleted.RestoreWithNeeds(EntryOf(deleted, LibraryItemKindEnum.Group, Pair.ID).ID);

        Assert.Empty(restored.TrashList);
        Assert.Equal([Pair.ID], restored.GroupList.Select(x => x.ID));
        Assert.Equal(new[] { Loud.ID, Quiet.ID }.Order(), restored.BlocksOf(restored.GroupList[0]).Select(x => x.ID).Order());
    }

    [Fact]
    public void RestoreWithNeeds_ABlockWithItsColor_PutsTheColorBackAndTheBlockKeepsItsRule()
    {
        Library deleted = Sample().WithoutBlock(Loud.ID).WithoutColor(Red.ID);

        Library restored = deleted.RestoreWithNeeds(EntryOf(deleted, LibraryItemKindEnum.Block, Loud.ID).ID);

        Assert.Empty(restored.TrashList);
        Assert.True(restored.TryGetColor(Red.ID, out _));
        Assert.Equal(Red.ID, restored.BlockList.Single(x => x.ID == Loud.ID).ColorIDOf(FilterKeywordEnum.SetTextColor));
    }

    [Fact]
    public void RestoreWithNeeds_OfWhatIsNotThere_IsTheSameLibrary()
    {
        Library library = Sample().WithoutBlock(Quiet.ID);

        Assert.Same(library, library.RestoreWithNeeds(Guid.NewGuid()));
    }

    [Fact]
    public void WithoutTrashEntry_DropsThatEntryOnly_AndNothingForAnEntryThatIsNotThere()
    {
        Library deleted = Sample().WithoutBlock(Quiet.ID).WithoutBlock(Loud.ID);
        TrashEntry first = EntryOf(deleted, LibraryItemKindEnum.Block, Quiet.ID);

        Library dropped = deleted.WithoutTrashEntry(first.ID);

        Assert.Equal([Loud.ID], dropped.TrashList.Select(x => x.ItemID));
        Assert.False(dropped.TryGetBlock(Quiet.ID, out _));
        Assert.Same(deleted, deleted.WithoutTrashEntry(Guid.NewGuid()));
    }
}
