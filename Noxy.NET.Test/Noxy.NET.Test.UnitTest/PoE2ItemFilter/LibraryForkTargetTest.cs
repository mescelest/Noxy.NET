using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using static Noxy.NET.Test.PoE2ItemFilter.SubscribedSample;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class LibraryForkTargetTest
{
    private static readonly LibraryLink GroupLink = new()
    {
        PublicationID = Guid.NewGuid(),
        Role = PublicationRoleEnum.Subscriber,
        RootKind = LibraryItemKindEnum.Group,
        RootID = TakenGroup.ID,
        ItemList = [new(LibraryItemKindEnum.Group, TakenGroup.ID), new(LibraryItemKindEnum.Block, Taken.ID), new(LibraryItemKindEnum.Block, Second.ID)]
    };

    // The filter was subscribed first, then one of its groups on its own.
    private static Library Both => Sample.WithLink(GroupLink);

    [Fact]
    public void AnItemWithItsOwnSubscription_IsForkedByThat()
    {
        Assert.Equal(GroupLink.ID, LibrarySubscription.LinkToFork(Both, LibraryItemKindEnum.Group, TakenGroup.ID)!.ID);
    }

    [Fact]
    public void AnItemBelowARoot_IsForkedByWhatItCameWith()
    {
        Assert.Equal(Link.ID, LibrarySubscription.LinkToFork(Sample, LibraryItemKindEnum.Group, TakenGroup.ID)!.ID);
    }

    [Fact]
    public void AnOwnItem_HasNothingToFork()
    {
        Assert.Null(LibrarySubscription.LinkToFork(Sample, LibraryItemKindEnum.Group, OwnGroup.ID));
    }

    [Fact]
    public void TheCopyOfTheRoot_IsFound_EvenWhenTheOriginalStays()
    {
        Library forked = LibrarySubscription.Fork(Both, GroupLink.ID).Library;

        Guid? copy = LibrarySubscription.CopyIn(Both, forked, LibraryItemKindEnum.Group);

        Assert.True(forked.Contains(LibraryItemKindEnum.Group, TakenGroup.ID));
        Assert.NotNull(copy);
        Assert.False(forked.IsReadOnly(LibraryItemKindEnum.Group, copy.Value));
    }
}
