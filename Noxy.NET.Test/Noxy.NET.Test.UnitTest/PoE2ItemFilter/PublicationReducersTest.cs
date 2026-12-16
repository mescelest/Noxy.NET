using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;
using static Noxy.NET.Test.PoE2ItemFilter.SubscribedSample;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class PublicationReducersTest
{
    private static readonly LibraryState State = new() { Library = Sample, OpenFilterID = TakenFilter.ID };

    private static PublishedPackage Package() => new(Link.PublicationID, 1, DateTimeOffset.UnixEpoch, LibraryItemKindEnum.Filter, TakenFilter.ID, Sample.ClosureOf(LibraryItemKindEnum.Filter, TakenFilter.ID).Export);

    [Fact]
    public void Subscribed_AddsTheItems()
    {
        LibraryState empty = State.WithLibrary(State.Library) with { Library = new Library() };

        LibraryState result = LibraryReducers.ReduceSubscribed(empty, new(Package(), "h"));

        Assert.Equal(TakenFilter.ID, Assert.Single(result.Library.FilterList).ID);
        Assert.Equal(TakenFilter.ID, result.OpenFilterID);
    }

    [Fact]
    public void RemoveSubscription_OfTheOpenFilter_OpensAnother()
    {
        LibraryState result = LibraryReducers.ReduceRemoveSubscription(State, new(Link.ID));

        Assert.Equal(OwnFilter.ID, result.OpenFilterID);
    }

    [Fact]
    public void Fork_OfTheOpenFilter_OpensTheCopy()
    {
        LibraryState result = LibraryReducers.ReduceFork(State, new(Link.ID));

        Assert.NotEqual(TakenFilter.ID, result.OpenFilterID);
        Assert.Equal("Taken filter", result.OpenFilter!.Name);
    }

    [Fact]
    public void Published_AddsAnOwnerLink_ThatLeavesSubscribedItemsReadOnly()
    {
        LibraryState state = State with { Library = Sample.WithFilter(OwnFilter.ID, x => x.WithGroupAdded(TakenGroup.ID)) };
        PublishedPackage package = new(Guid.NewGuid(), 1, DateTimeOffset.UnixEpoch, LibraryItemKindEnum.Filter, OwnFilter.ID, state.Library.ClosureOf(LibraryItemKindEnum.Filter, OwnFilter.ID).Export);

        LibraryState result = LibraryReducers.ReducePublished(state, new(new(package.PublicationID, LibraryItemKindEnum.Filter, OwnFilter.ID, "Own filter", "Kim", 1, DateTimeOffset.UnixEpoch, true, false), package, "h"));

        LibraryLink owner = result.Library.LinkOfRoot(LibraryItemKindEnum.Filter, OwnFilter.ID)!;
        Assert.Equal(PublicationRoleEnum.Owner, owner.Role);
        Assert.True(result.Library.IsReadOnly(LibraryItemKindEnum.Group, TakenGroup.ID));

        LibraryState again = LibraryReducers.ReducePublished(result, new(new(package.PublicationID, LibraryItemKindEnum.Filter, OwnFilter.ID, "Own filter", "Kim", 2, DateTimeOffset.UnixEpoch, true, false), package with { Version = 2 }, "h2"));

        Assert.Equal((2, owner.ID), (again.Library.LinkOfRoot(LibraryItemKindEnum.Filter, OwnFilter.ID)!.Version, again.Library.LinkOfRoot(LibraryItemKindEnum.Filter, OwnFilter.ID)!.ID));
    }

    [Fact]
    public void AccountLoaded_AgainForTheSameAccount_KeepsWhatIsKnown()
    {
        AccountLoadedAction loaded = new(new("http://server", "a@example.com", "token", true, 0));
        PublicationState signedIn = PublicationReducers.ReduceAccountLoaded(new(), loaded) with { IsPublisherNameKnown = true, IsPublished = true };

        // A sync that reports a problem reads the account again.
        PublicationState again = PublicationReducers.ReduceAccountLoaded(signedIn, new(new("http://server", "a@example.com", "new token", true, 1)));

        Assert.True(again.IsPublisherNameKnown);
        Assert.True(again.IsPublished);
    }

    [Fact]
    public void AccountLoaded_ForAnotherAccount_ForgetsWhatWasKnown()
    {
        PublicationState signedIn = PublicationReducers.ReduceAccountLoaded(new(), new(new("http://server", "a@example.com", "token", true, 0))) with { IsPublisherNameKnown = true };

        Assert.False(PublicationReducers.ReduceAccountLoaded(signedIn, new(new("http://server", "b@example.com", "token", true, 0))).IsPublisherNameKnown);
        Assert.False(PublicationReducers.ReduceAccountLoaded(signedIn, new(null)).IsPublisherNameKnown);
    }

    [Fact]
    public void DuplicateGroup_WithASubscribedFilterOpen_StillMakesTheCopy()
    {
        LibraryState result = LibraryReducers.ReduceDuplicateGroup(State, new(TakenGroup.ID));

        Assert.Equal(Sample.GroupList.Count + 1, result.Library.GroupList.Count);
        Assert.Equal(2, result.Library.FilterList.First(x => x.ID == TakenFilter.ID).GroupRefList.Count);
    }
}
