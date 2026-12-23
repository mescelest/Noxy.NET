using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Getting your own publication back into the library.
public class LibraryRestoreTest
{
    private static readonly FilterBlock Block = new() { Name = "B" };
    private static readonly FilterBlock Extra = new() { Name = "Extra" };
    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [Block.ID] };

    private static readonly PublishedPackage Package = new(Guid.NewGuid(), 3, DateTimeOffset.UnixEpoch, LibraryItemKindEnum.Group, Group.ID,
        new Library().WithBlock(Block).WithGroup(Group).ClosureOf(LibraryItemKindEnum.Group, Group.ID).Export);

    private static Library Restored(Library library) => LibraryPublishing.WithRestored(library, Package, "h");

    private static void AssertOwned(Library library)
    {
        LibraryLink link = Assert.Single(library.LinkList);
        Assert.Equal((Package.PublicationID, PublicationRoleEnum.Owner, 3, "h"), (link.PublicationID, link.Role, link.Version, link.Hash));
        Assert.Equal(2, link.ItemList.Count);
    }

    [Fact]
    public void Restore_IntoAnEmptyLibrary_AddsTheItemsWithAnOwnerLink()
    {
        Library result = Restored(new Library());

        Assert.Equal([Block.ID], Assert.Single(result.GroupList).BlockIDList);
        Assert.Equal("B", Assert.Single(result.BlockList).Name);
        AssertOwned(result);
    }

    [Fact]
    public void Restore_OverOwnItems_TakesThePublishedContent_AndKeepsWhatElseIsThere()
    {
        Library library = new Library().WithBlock(Block with { Name = "Changed" }).WithBlock(Extra).WithGroup(Group with { BlockIDList = [Extra.ID] });

        Library result = Restored(library);

        Assert.Equal(["B", "Extra"], result.BlockList.Select(x => x.Name));
        Assert.Equal([Block.ID], Assert.Single(result.GroupList).BlockIDList);
    }

    [Fact]
    public void Restore_WithAnExistingOwnerLink_UpdatesIt()
    {
        LibraryLink old = new() { PublicationID = Package.PublicationID, Role = PublicationRoleEnum.Owner, Version = 1, RootKind = LibraryItemKindEnum.Group, RootID = Group.ID };

        Library result = Restored(new Library().WithLink(old));

        Assert.Equal(old.ID, Assert.Single(result.LinkList).ID);
        AssertOwned(result);
    }

    [Fact]
    public void Restore_WhatIsInTheTrash_ComesBackOnce_AndLeavesTheTrash()
    {
        LibraryGroup own = new() { Name = "Own", BlockIDList = [Block.ID] };
        Library library = new Library().WithBlock(Block).WithGroup(Group).WithGroup(own).WithoutBlock(Block.ID).WithoutGroup(Group.ID);

        Library result = Restored(library);

        Assert.Empty(result.TrashList);
        Assert.Single(result.BlockList);
        Assert.Equal(2, result.GroupList.Count);
        // The group of one's own that lost the block has it again.
        Assert.Equal([Block.ID], result.GroupList.Single(x => x.ID == own.ID).BlockIDList);
    }

    [Fact]
    public void Restore_ASubscribedItemBelow_StaysWithItsSubscription()
    {
        LibraryLink subscription = new() { PublicationID = Guid.NewGuid(), Role = PublicationRoleEnum.Subscriber, RootKind = LibraryItemKindEnum.Block, RootID = Block.ID, ItemList = [new(LibraryItemKindEnum.Block, Block.ID)] };
        Library library = new Library().WithBlock(Block with { Name = "Theirs" }).WithLink(subscription);

        Library result = Restored(library);

        Assert.Equal("Theirs", Assert.Single(result.BlockList).Name);
        Assert.Equal(new(LibraryItemKindEnum.Group, Group.ID), Assert.Single(result.LinkList.Single(x => x.Role == PublicationRoleEnum.Owner).ItemList));
    }
}
