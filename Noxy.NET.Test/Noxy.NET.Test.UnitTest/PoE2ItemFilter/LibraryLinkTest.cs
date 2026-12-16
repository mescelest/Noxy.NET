using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the library remembers about the publications it took items from or gave items to.
public class LibraryLinkTest
{
    private static readonly FilterBlock Block = new() { Name = "B" };
    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [Block.ID] };

    private static LibraryLink Link(PublicationRoleEnum role) => new()
    {
        PublicationID = Guid.NewGuid(),
        Role = role,
        Version = 1,
        RootKind = LibraryItemKindEnum.Group,
        RootID = Group.ID,
        ItemList = [new(LibraryItemKindEnum.Group, Group.ID), new(LibraryItemKindEnum.Block, Block.ID)]
    };

    private static Library Sample() => new Library().WithBlock(Block).WithGroup(Group);

    [Fact]
    public void IsReadOnly_OnlyForItemsHeldBySubscriberLinksAlone()
    {
        Library subscribed = Sample().WithLink(Link(PublicationRoleEnum.Subscriber));

        Assert.True(subscribed.IsReadOnly(LibraryItemKindEnum.Block, Block.ID));
        Assert.False(subscribed.WithLink(Link(PublicationRoleEnum.Owner)).IsReadOnly(LibraryItemKindEnum.Block, Block.ID));
        Assert.False(Sample().IsReadOnly(LibraryItemKindEnum.Block, Block.ID));
    }

    [Fact]
    public void LinkOfRoot_FindsByKindAndID_NotByItems()
    {
        LibraryLink link = Link(PublicationRoleEnum.Subscriber);
        Library library = Sample().WithLink(link);

        Assert.Equal(link.ID, library.LinkOfRoot(LibraryItemKindEnum.Group, Group.ID)!.ID);
        Assert.Null(library.LinkOfRoot(LibraryItemKindEnum.Block, Block.ID));
    }

    [Fact]
    public void WithLink_ReplacesByID()
    {
        LibraryLink link = Link(PublicationRoleEnum.Owner);

        Library library = Sample().WithLink(link).WithLink(link with { Version = 2 });

        Assert.Equal(2, Assert.Single(library.LinkList).Version);
        Assert.Empty(library.WithoutLink(link.ID).LinkList);
    }
}
