using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using static Noxy.NET.Test.PoE2ItemFilter.SubscribedSample;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Taking a publication as a copy of one's own, without subscribing.
public class LibraryCopyTest
{
    public static PublishedPackage Package() => new(Guid.NewGuid(), 1, DateTimeOffset.UnixEpoch, LibraryItemKindEnum.Filter, TakenFilter.ID, Sample.ClosureOf(LibraryItemKindEnum.Filter, TakenFilter.ID).Export);

    [Fact]
    public void AddCopy_AllItemsGetNewIDs_AndPointAtEachOther_WithNoLink()
    {
        PublishedPackage package = Package();

        ForkResult result = LibrarySubscription.AddCopy(new Library(), package);

        LibraryExport copy = result.Library.ClosureOf(LibraryItemKindEnum.Filter, result.RootID).Export;
        Guid[] oldIDList = [.. package.Keys.Select(x => x.ID)];
        Assert.Empty(result.Library.LinkList);
        Assert.Equal("Taken filter", copy.Filter!.Name);
        Assert.Equal((2, 2, 1), (copy.GroupList.Count, copy.BlockList.Count, copy.ColorList.Count));
        Assert.Empty(oldIDList.Intersect(copy.GroupList.SelectMany(x => x.BlockIDList.Append(x.ID))));
        Assert.Empty(oldIDList.Intersect(copy.BlockList.Select(x => x.ID).Concat(copy.ColorList.Select(x => x.Color.ID)).Append(result.RootID)));
    }

    [Fact]
    public void AddCopy_OfASubscribedItem_LeavesTheSubscription()
    {
        ForkResult result = LibrarySubscription.AddCopy(Sample, Package());

        Assert.Equal(Link, Assert.Single(result.Library.LinkList));
        Assert.True(result.Library.IsReadOnly(LibraryItemKindEnum.Filter, TakenFilter.ID));
        Assert.False(result.Library.IsReadOnly(LibraryItemKindEnum.Filter, result.RootID));
        Assert.Equal((3, 5, 5), (result.Library.FilterList.Count, result.Library.BlockList.Count, result.Library.GroupList.Count));
    }
}
