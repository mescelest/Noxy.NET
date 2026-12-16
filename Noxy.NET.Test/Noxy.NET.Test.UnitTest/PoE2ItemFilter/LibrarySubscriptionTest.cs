using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class LibrarySubscriptionTest
{
    private static readonly FilterColor Red = new() { Name = "Red" };
    private static readonly FilterBlock Block = new FilterBlock { Name = "B" }.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID);
    private static readonly FilterBlock Extra = new() { Name = "Extra" };
    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [Block.ID, Extra.ID] };
    private static readonly Guid PublicationID = Guid.NewGuid();

    private static PublishedPackage Package(LibraryGroup group, int version = 1, int day = 1, Guid? publicationID = null)
    {
        Library source = new Library().WithColor(FilterColorTypeEnum.Text, Red).WithBlock(Block).WithBlock(Extra).WithGroup(group);

        return new(publicationID ?? PublicationID, version, new(2026, 12, day, 0, 0, 0, TimeSpan.Zero), LibraryItemKindEnum.Group, group.ID, source.ClosureOf(LibraryItemKindEnum.Group, group.ID).Export);
    }

    private static Library Subscribed() => LibrarySubscription.Subscribe(new Library(), Package(Group), "h1").Library;

    [Fact]
    public void Subscribe_AddsEverything_ReadOnly_WithALink()
    {
        Library library = Subscribed();

        LibraryLink link = Assert.Single(library.LinkList);
        Assert.Equal((PublicationRoleEnum.Subscriber, 1, Group.ID, "h1"), (link.Role, link.Version, link.RootID, link.Hash));
        Assert.Equal(4, link.ItemList.Count);
        Assert.True(library.IsReadOnly(LibraryItemKindEnum.Color, Red.ID));
        Assert.True(library.IsReadOnly(LibraryItemKindEnum.Group, Group.ID));
    }

    [Fact]
    public void Subscribe_KeepsAnItemOfYoursWithTheSameID_AndNamesIt()
    {
        Library mine = new Library().WithBlock(Block with { Name = "Mine" });

        SubscribeResult result = LibrarySubscription.Subscribe(mine, Package(Group), "h1");

        Assert.Equal([new(LibraryItemKindEnum.Block, Block.ID)], result.KeptList);
        Assert.Equal("Mine", result.Library.BlockList.Single(x => x.ID == Block.ID).Name);
        Assert.False(result.Library.IsReadOnly(LibraryItemKindEnum.Block, Block.ID));
    }

    [Fact]
    public void Subscribe_ToYourOwnRoot_ChangesNothing()
    {
        Library mine = new Library().WithGroup(Group);

        Assert.Same(mine, LibrarySubscription.Subscribe(mine, Package(Group), "h1").Library);
    }

    [Fact]
    public void Subscribe_Twice_ChangesNothing()
    {
        Library library = Subscribed();

        Assert.Same(library, LibrarySubscription.Subscribe(library, Package(Group, 2), "h2").Library);
    }

    [Fact]
    public void Update_Overwrites_Adds_AndRemovesWhatNothingUses()
    {
        Library library = Subscribed();
        FilterBlock added = new() { Name = "Added" };
        Library source = new Library().WithBlock(Block with { Name = "B2", RuleList = [] }).WithBlock(added).WithGroup(Group with { BlockIDList = [Block.ID, added.ID] });
        PublishedPackage next = Package(Group, 2, 2) with { Export = source.ClosureOf(LibraryItemKindEnum.Group, Group.ID).Export };

        Library updated = LibrarySubscription.Update(library, library.LinkList[0].ID, next, "h2");

        Assert.Equal(["B2", "Added"], updated.BlockList.Select(x => x.Name));
        Assert.Empty(updated.AllColors);
        Assert.Equal((2, "h2", 3), (updated.LinkList[0].Version, updated.LinkList[0].Hash, updated.LinkList[0].ItemList.Count));
        Assert.Empty(updated.TrashList);
    }

    [Fact]
    public void Update_KeepsARemovedItemThatYourGroupUses_AsAnOrdinaryItem()
    {
        LibraryGroup own = new() { Name = "Own", BlockIDList = [Extra.ID] };
        Library library = Subscribed().WithGroup(own);

        Library updated = LibrarySubscription.Update(library, library.LinkList[0].ID, Package(Group with { BlockIDList = [Block.ID] }, 2, 2), "h2");

        Assert.True(updated.TryGetBlock(Extra.ID, out _));
        Assert.False(updated.IsReadOnly(LibraryItemKindEnum.Block, Extra.ID));
    }

    [Fact]
    public void Update_WithoutItsRoot_ChangesNothing()
    {
        Library library = Subscribed();
        PublishedPackage broken = Package(Group, 2, 2) with { Export = new() };

        Assert.Same(library, LibrarySubscription.Update(library, library.LinkList[0].ID, broken, "h2"));
    }

    [Fact]
    public void SharedBlock_TakesTheVersionPublishedLast()
    {
        LibraryGroup other = new() { Name = "Other", BlockIDList = [Block.ID] };
        PublishedPackage older = Package(other, 1, 1, Guid.NewGuid());
        Library source = new Library().WithBlock(Block with { Name = "Newer", RuleList = [] }).WithGroup(Group with { BlockIDList = [Block.ID] });
        PublishedPackage newer = Package(Group, 1, 5) with { Export = source.ClosureOf(LibraryItemKindEnum.Group, Group.ID).Export };

        Library newerFirst = LibrarySubscription.Subscribe(LibrarySubscription.Subscribe(new Library(), newer, "n").Library, older, "o").Library;
        Library olderFirst = LibrarySubscription.Subscribe(LibrarySubscription.Subscribe(new Library(), older, "o").Library, newer, "n").Library;

        Assert.Equal("Newer", newerFirst.BlockList.Single().Name);
        Assert.Equal("Newer", olderFirst.BlockList.Single().Name);
        Assert.Equal(2, newerFirst.LinkList.Count);
    }
}
