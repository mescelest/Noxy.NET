using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.Organise;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Shared.Models;
using Noxy.NET.Test.MediaPlayer.Fakes;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FeatureOrganiseReducersTest
{
    private static List<Guid> NewIDList(int count) => Enumerable.Range(0, count).Select(_ => Guid.CreateVersion7()).ToList();

    // The ticks of an Organise selection, which has the limit.
    private static RowSelection Ticked(IEnumerable<Guid> keys) => RowSelection.Of(keys, PresentationConstants.OrganiseSelectionLimit);

    [Fact]
    public void FilterToggled_ClearsTheSelection()
    {
        FeatureOrganiseState state = new() { Selection = Ticked([Guid.CreateVersion7()]) };

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Artist, MetadataFilter.Item(Guid.CreateVersion7())));

        Assert.Empty(state.Selection.KeySet);
    }

    [Fact]
    public void FilterCleared_ClearsTheSelection_OfAKindAndOfAll()
    {
        FeatureOrganiseState state = new() { ArtistFilter = MetadataFilter.Item(Guid.CreateVersion7()), Selection = Ticked([Guid.CreateVersion7()]) };

        Assert.Empty(FeatureOrganiseReducers.ReduceFilterCleared(state, new(MetadataKindEnum.Artist)).Selection.KeySet);
        Assert.Empty(FeatureOrganiseReducers.ReduceFilterCleared(state, new(null)).Selection.KeySet);
    }

    [Fact]
    public void FilterToggled_SameItemTwice_Clears()
    {
        Guid id = Guid.CreateVersion7();
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceFilterToggled(new(), new(MetadataKindEnum.Artist, MetadataFilter.Item(id)));
        Assert.Equal(MetadataFilter.Item(id), state.ArtistFilter);

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Artist, MetadataFilter.Item(id)));

        Assert.False(state.ArtistFilter.IsSet);
        Assert.False(state.HasFilter);
    }

    [Fact]
    public void FilterToggled_AnotherItemOfTheKind_Replaces()
    {
        Guid first = Guid.CreateVersion7();
        Guid second = Guid.CreateVersion7();
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceFilterToggled(new(), new(MetadataKindEnum.Genre, MetadataFilter.Item(first)));

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Genre, MetadataFilter.Item(second)));

        Assert.Equal(MetadataFilter.Item(second), state.GenreFilter);
    }

    [Fact]
    public void FilterToggled_DifferentKinds_Combine()
    {
        Guid artist = Guid.CreateVersion7();
        Guid album = Guid.CreateVersion7();
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceFilterToggled(new(), new(MetadataKindEnum.Artist, MetadataFilter.Item(artist)));

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Album, MetadataFilter.Item(album)));

        Assert.Equal(MetadataFilter.Item(artist), state.FilterOf(MetadataKindEnum.Artist));
        Assert.Equal(MetadataFilter.Item(album), state.FilterOf(MetadataKindEnum.Album));
        Assert.False(state.FilterOf(MetadataKindEnum.Genre).IsSet);
    }

    [Fact]
    public void FilterCleared_OfAKind_LeavesTheOthers()
    {
        FeatureOrganiseState state = new() { ArtistFilter = MetadataFilter.Item(Guid.CreateVersion7()), GenreFilter = MetadataFilter.Item(Guid.CreateVersion7()) };

        state = FeatureOrganiseReducers.ReduceFilterCleared(state, new(MetadataKindEnum.Artist));

        Assert.False(state.ArtistFilter.IsSet);
        Assert.True(state.GenreFilter.IsSet);
    }

    [Fact]
    public void FilterCleared_Null_ClearsAll()
    {
        FeatureOrganiseState state = new() { ArtistFilter = MetadataFilter.Item(Guid.CreateVersion7()), AlbumFilter = MetadataFilter.Item(Guid.CreateVersion7()), GenreFilter = MetadataFilter.Item(Guid.CreateVersion7()) };

        state = FeatureOrganiseReducers.ReduceFilterCleared(state, new(null));

        Assert.False(state.HasFilter);
    }

    [Fact]
    public void MetadataListLoaded_ClearsAFilterWhoseItemIsGone()
    {
        Guid kept = Guid.CreateVersion7();
        Guid gone = Guid.CreateVersion7();
        FeatureOrganiseState state = new() { ArtistFilter = MetadataFilter.Item(kept), AlbumFilter = MetadataFilter.Item(gone), GenreFilter = MetadataFilter.Item(gone) };

        state = FeatureOrganiseReducers.ReduceMetadataListLoaded(state, new([FakeApiClient.ArtistFor(kept, "Kept")], [], []));

        Assert.Equal(MetadataFilter.Item(kept), state.ArtistFilter);
        Assert.False(state.AlbumFilter.IsSet);
        Assert.False(state.GenreFilter.IsSet);
    }

    [Fact]
    public void FilterToggled_None_SetsItAndTheSameAgainClears()
    {
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceFilterToggled(new(), new(MetadataKindEnum.Artist, MetadataFilter.None));
        Assert.True(state.ArtistFilter.IsNone);
        Assert.True(state.HasFilter);

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Artist, MetadataFilter.None));

        Assert.False(state.ArtistFilter.IsSet);
        Assert.False(state.HasFilter);
    }

    [Fact]
    public void FilterToggled_NoneAndAnItemOfTheKind_ReplaceEachOther()
    {
        Guid id = Guid.CreateVersion7();
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceFilterToggled(new(), new(MetadataKindEnum.Album, MetadataFilter.Item(id)));

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Album, MetadataFilter.None));
        Assert.True(state.AlbumFilter.IsNone);
        Assert.Null(state.AlbumFilter.ItemID);

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Album, MetadataFilter.Item(id)));
        Assert.False(state.AlbumFilter.IsNone);
        Assert.Equal(id, state.AlbumFilter.ItemID);
    }

    [Fact]
    public void FilterToggled_NoneCombinesWithAnotherKind()
    {
        Guid genre = Guid.CreateVersion7();
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceFilterToggled(new(), new(MetadataKindEnum.Artist, MetadataFilter.None));

        state = FeatureOrganiseReducers.ReduceFilterToggled(state, new(MetadataKindEnum.Genre, MetadataFilter.Item(genre)));

        Assert.True(state.ArtistFilter.IsNone);
        Assert.Equal(genre, state.GenreFilter.ItemID);
    }

    [Fact]
    public void MetadataListLoaded_KeepsANoneFilter()
    {
        FeatureOrganiseState state = new() { ArtistFilter = MetadataFilter.None, GenreFilter = MetadataFilter.None };

        state = FeatureOrganiseReducers.ReduceMetadataListLoaded(state, new([], [], []));

        Assert.True(state.ArtistFilter.IsNone);
        Assert.True(state.GenreFilter.IsNone);
    }

    [Fact]
    public void LibraryMediaLoaded_DropsTickedIDsNotInTheLibrary()
    {
        var media = MediaFileFactory.Create("Kept");
        FeatureOrganiseState state = new() { Selection = Ticked([media.ID, Guid.CreateVersion7()]) };

        state = FeatureOrganiseReducers.ReduceLibraryMediaLoaded(state, new([media]));

        Assert.Equal([media.ID], state.Selection.KeySet);
    }

    [Fact]
    public void VisibleSelected_TicksTheShown_AndLeavesHiddenTicksAlone()
    {
        Guid hidden = Guid.CreateVersion7();
        List<Guid> shown = NewIDList(3);
        FeatureOrganiseState state = new() { Selection = Ticked([hidden]) };

        state = FeatureOrganiseReducers.ReduceVisibleSelected(state, new(shown));

        Assert.Equal(4, state.Selection.KeySet.Count);
        Assert.Contains(hidden, state.Selection.KeySet);
    }

    [Fact]
    public void VisibleSelected_WhenAllShownAreTicked_UntickThemOnly()
    {
        Guid hidden = Guid.CreateVersion7();
        List<Guid> shown = NewIDList(3);
        FeatureOrganiseState state = new() { Selection = Ticked([hidden, .. shown]) };

        state = FeatureOrganiseReducers.ReduceVisibleSelected(state, new(shown));

        Assert.Equal([hidden], state.Selection.KeySet);
    }

    [Fact]
    public void VisibleSelected_With1500Shown_TicksOnlyTheFirst1000InOrder()
    {
        List<Guid> shown = NewIDList(1500);

        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceVisibleSelected(new(), new(shown));

        Assert.Equal(PresentationConstants.OrganiseSelectionLimit, state.Selection.KeySet.Count);
        Assert.True(shown.Take(1000).All(state.Selection.KeySet.Contains));
        Assert.DoesNotContain(shown[1000], state.Selection.KeySet);
    }

    [Fact]
    public void VisibleSelected_WithSomeAlreadyTicked_TicksOnlyWhatFits()
    {
        List<Guid> ticked = NewIDList(990);
        List<Guid> shown = NewIDList(30);
        FeatureOrganiseState state = new() { Selection = Ticked([.. ticked]) };

        state = FeatureOrganiseReducers.ReduceVisibleSelected(state, new(shown));

        Assert.Equal(1000, state.Selection.KeySet.Count);
        Assert.True(shown.Take(10).All(state.Selection.KeySet.Contains));
        Assert.DoesNotContain(shown[10], state.Selection.KeySet);
    }

    [Fact]
    public void SelectionToggled_At1000_IgnoresATick_ButAllowsAnUntick()
    {
        List<Guid> ticked = NewIDList(1000);
        FeatureOrganiseState state = new() { Selection = Ticked([.. ticked]) };

        FeatureOrganiseState ignored = FeatureOrganiseReducers.ReduceSelectionToggled(state, new(Guid.CreateVersion7()));
        FeatureOrganiseState unticked = FeatureOrganiseReducers.ReduceSelectionToggled(state, new(ticked[0]));

        Assert.Equal(1000, ignored.Selection.KeySet.Count);
        Assert.Equal(999, unticked.Selection.KeySet.Count);
    }

    [Fact]
    public void SelectionToggled_BelowTheLimit_TicksAndUnticks()
    {
        Guid id = Guid.CreateVersion7();

        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceSelectionToggled(new(), new(id));
        Assert.Contains(id, state.Selection.KeySet);

        state = FeatureOrganiseReducers.ReduceSelectionToggled(state, new(id));
        Assert.Empty(state.Selection.KeySet);
    }

    // The limit is the state's to decide (the selection only keeps it), so it must still be there after every change.
    [Fact]
    public void TheSelection_HasTheLimit_AtTheStart_AndAfterEveryChange()
    {
        int limit = PresentationConstants.OrganiseSelectionLimit;
        FeatureOrganiseState ticked = new() { Selection = Ticked(NewIDList(3)) };

        Assert.Equal(limit, new FeatureOrganiseState().Selection.Limit);
        Assert.Equal(limit, FeatureOrganiseReducers.ReduceFilterToggled(ticked, new(MetadataKindEnum.Artist, MetadataFilter.Item(Guid.CreateVersion7()))).Selection.Limit);
        Assert.Equal(limit, FeatureOrganiseReducers.ReduceFilterCleared(ticked, new(null)).Selection.Limit);
        Assert.Equal(limit, FeatureOrganiseReducers.ReduceSelectionCleared(ticked, new()).Selection.Limit);
        Assert.Equal(limit, FeatureOrganiseReducers.ReduceLibraryMediaLoaded(ticked, new([])).Selection.Limit);
        Assert.Equal(limit, FeatureOrganiseReducers.ReduceReset(ticked, new()).Selection.Limit);
    }

    [Fact]
    public void SelectionCleared_UnticksEverything()
    {
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceSelectionCleared(new() { Selection = Ticked([.. NewIDList(3)]) }, new());

        Assert.Empty(state.Selection.KeySet);
    }

    [Fact]
    public void Reset_ReturnsTheStartState()
    {
        FeatureOrganiseState state = new()
        {
            Tab = MetadataKindEnum.Genre, Search = "x", Sort = LibrarySortEnum.Artist, Descending = true, Selection = Ticked([Guid.CreateVersion7()]), ArtistFilter = MetadataFilter.Item(Guid.CreateVersion7())
        };

        FeatureOrganiseState result = FeatureOrganiseReducers.ReduceReset(state, new());

        Assert.Equal(MetadataKindEnum.Artist, result.Tab);
        Assert.False(result.HasFilter);
        Assert.Empty(result.Selection.KeySet);
        Assert.Equal(string.Empty, result.Search);
        Assert.False(result.Descending);
    }

    [Fact]
    public void SortChanged_SameSortReverses_NewSortStartsAscending()
    {
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceSortChanged(new(), new(LibrarySortEnum.Title));
        Assert.True(state.Descending);

        state = FeatureOrganiseReducers.ReduceSortChanged(state, new(LibrarySortEnum.Artist));

        Assert.Equal(LibrarySortEnum.Artist, state.Sort);
        Assert.False(state.Descending);
    }

    [Fact]
    public void TabAndSearchChanged_SetTheirValues()
    {
        FeatureOrganiseState state = FeatureOrganiseReducers.ReduceTabChanged(new(), new(MetadataKindEnum.Album));
        state = FeatureOrganiseReducers.ReduceSearchChanged(state, new("abc"));

        Assert.Equal(MetadataKindEnum.Album, state.Tab);
        Assert.Equal("abc", state.Search);
    }
}
