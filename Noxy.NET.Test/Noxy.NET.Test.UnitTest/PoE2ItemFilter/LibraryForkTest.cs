using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using static Noxy.NET.Test.PoE2ItemFilter.SubscribedSample;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Making a subscription your own, and giving it up.
public class LibraryForkTest
{
    [Fact]
    public void Fork_CopiesUnderNewIDs_AndTheCopyIsEditable()
    {
        ForkResult result = LibrarySubscription.Fork(Sample, Link.ID);

        LibraryExport forked = result.Library.ClosureOf(LibraryItemKindEnum.Filter, result.RootID).Export;
        Guid[] oldIDList = [.. Link.ItemList.Select(x => x.ID)];
        Assert.Empty(result.Library.LinkList);
        Assert.NotEqual(TakenFilter.ID, result.RootID);
        Assert.Equal("Taken filter", forked.Filter!.Name);
        Assert.Empty(oldIDList.Intersect(forked.GroupList.SelectMany(x => x.BlockIDList.Append(x.ID))));
        Assert.Empty(oldIDList.Intersect(forked.ColorList.Select(x => x.Color.ID)));
        Assert.Empty(oldIDList.Intersect(forked.BlockList.Select(x => x.ID)));
        Assert.Equal((2, 2, 1), (forked.GroupList.Count, forked.BlockList.Count, forked.ColorList.Count));
        Assert.Equal((3, 3, 2), (result.Library.BlockList.Count, result.Library.GroupList.Count, result.Library.FilterList.Count));
        Assert.Empty(result.Library.TrashList);
    }

    [Fact]
    public void Fork_PointsYourOwnFilterAtTheCopy_WithItsSwitch()
    {
        Library library = Sample.WithFilter(OwnFilter.ID, x => x.WithGroupAdded(TakenGroup.ID).WithGroupEnabled(TakenGroup.ID, false));

        ForkResult result = LibrarySubscription.Fork(library, Link.ID);

        FilterGroupRef groupRef = result.Library.FilterList.Single(x => x.ID == OwnFilter.ID).GroupRefList[1];
        Assert.NotEqual(TakenGroup.ID, groupRef.GroupID);
        Assert.False(groupRef.IsEnabled);
        Assert.Equal("Taken group", result.Library.GroupList.Single(x => x.ID == groupRef.GroupID).Name);
    }

    [Fact]
    public void Fork_LeavesAnItemAnotherSubscriptionHolds()
    {
        LibraryLink other = new() { PublicationID = Guid.NewGuid(), Role = PublicationRoleEnum.Subscriber, RootKind = LibraryItemKindEnum.Block, RootID = Second.ID, ItemList = [new(LibraryItemKindEnum.Block, Second.ID)] };

        ForkResult result = LibrarySubscription.Fork(Sample.WithLink(other), Link.ID);

        Assert.True(result.Library.IsReadOnly(LibraryItemKindEnum.Block, Second.ID));
        Assert.Equal(4, result.Library.BlockList.Count);
    }

    [Fact]
    public void Remove_DropsItems_AndAddsNothingToTheTrash()
    {
        Library result = LibrarySubscription.Remove(Sample, Link.ID);

        Assert.Empty(result.LinkList);
        Assert.Empty(result.AllColors);
        Assert.Equal([Own.ID], result.BlockList.Select(x => x.ID));
        Assert.Equal([OwnGroup.ID], result.GroupList.Select(x => x.ID));
        Assert.Equal([OwnFilter.ID], result.FilterList.Select(x => x.ID));
        Assert.Empty(result.TrashList);
    }

    [Fact]
    public void Remove_KeepsAColorYourBlockUses()
    {
        Library library = Sample.WithBlock(Own.ID, x => x.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID));

        Library result = LibrarySubscription.Remove(library, Link.ID);

        Assert.Equal([Red.ID], result.AllColors.Select(x => x.ID));
        Assert.False(result.IsReadOnly(LibraryItemKindEnum.Color, Red.ID));
    }

    [Fact]
    public void ForkThenSubscribeAgain_GivesAFreshCopyBesideTheFork()
    {
        PublishedPackage package = new(Link.PublicationID, 1, DateTimeOffset.UnixEpoch, LibraryItemKindEnum.Filter, TakenFilter.ID, Sample.ClosureOf(LibraryItemKindEnum.Filter, TakenFilter.ID).Export);

        Library result = LibrarySubscription.Subscribe(LibrarySubscription.Fork(Sample, Link.ID).Library, package, "h").Library;

        Assert.Equal(3, result.FilterList.Count);
        Assert.True(result.IsReadOnly(LibraryItemKindEnum.Filter, TakenFilter.ID));
        Assert.Equal(5, result.BlockList.Count);
    }
}
