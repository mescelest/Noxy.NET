using System.ComponentModel;
using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Features.MetadataList;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Organise;

public static class FeatureOrganiseReducers
{
    [ReducerMethod]
    public static FeatureOrganiseState ReduceTabChanged(FeatureOrganiseState state, ActionOrganiseTabChanged action)
    {
        return state with { Tab = action.Tab };
    }

    [ReducerMethod]
    public static FeatureOrganiseState ReduceSearchChanged(FeatureOrganiseState state, ActionOrganiseSearchChanged action)
    {
        return state with { Search = action.Search };
    }

    // The same sort again reverses it; a new sort starts ascending.
    [ReducerMethod]
    public static FeatureOrganiseState ReduceSortChanged(FeatureOrganiseState state, ActionOrganiseSortChanged action)
    {
        return state with { Sort = action.Sort, Descending = action.Sort == state.Sort && !state.Descending };
    }

    // The same filter again clears it; another item (or none) of the kind replaces it. The files shown change, so the ticks go.
    [ReducerMethod]
    public static FeatureOrganiseState ReduceFilterToggled(FeatureOrganiseState state, ActionOrganiseFilterToggled action)
    {
        MetadataFilter next = state.FilterOf(action.Kind).Toggled(action.Filter);

        return WithFilter(state, action.Kind, next) with { Selection = state.Selection.Clear() };
    }

    [ReducerMethod]
    public static FeatureOrganiseState ReduceFilterCleared(FeatureOrganiseState state, ActionOrganiseFilterCleared action)
    {
        FeatureOrganiseState cleared = action.Kind is null
            ? state with { ArtistFilter = default, AlbumFilter = default, GenreFilter = default }
            : WithFilter(state, action.Kind.Value, MetadataFilter.Unset);

        return cleared with { Selection = state.Selection.Clear() };
    }

    // Unticking always works; ticking is ignored at the limit.
    [ReducerMethod]
    public static FeatureOrganiseState ReduceSelectionToggled(FeatureOrganiseState state, ActionOrganiseSelectionToggled action)
    {
        return state with { Selection = state.Selection.Toggle(action.MediaFileID) };
    }

    // Unticks the shown ones when all of them are ticked; else ticks them in order until the limit. A hidden tick is never touched.
    [ReducerMethod]
    public static FeatureOrganiseState ReduceVisibleSelected(FeatureOrganiseState state, ActionOrganiseVisibleSelected action)
    {
        return state with { Selection = state.Selection.ToggleAll(action.VisibleIDList) };
    }

    [ReducerMethod]
    public static FeatureOrganiseState ReduceSelectionCleared(FeatureOrganiseState state, ActionOrganiseSelectionCleared action)
    {
        return state with { Selection = state.Selection.Clear() };
    }

    [ReducerMethod]
    public static FeatureOrganiseState ReduceReset(FeatureOrganiseState state, ActionOrganiseReset action)
    {
        return new();
    }

    // A filter whose item is gone from the lists cannot stay.
    [ReducerMethod]
    public static FeatureOrganiseState ReduceMetadataListLoaded(FeatureOrganiseState state, ActionMetadataListLoaded action)
    {
        HashSet<Guid> artistSet = action.ArtistList.Select(x => x.ID).ToHashSet();
        HashSet<Guid> albumSet = action.AlbumList.Select(x => x.ID).ToHashSet();
        HashSet<Guid> genreSet = action.GenreList.Select(x => x.ID).ToHashSet();

        return state with
        {
            ArtistFilter = Kept(state.ArtistFilter, artistSet),
            AlbumFilter = Kept(state.AlbumFilter, albumSet),
            GenreFilter = Kept(state.GenreFilter, genreSet)
        };
    }

    // A media file that left the library cannot stay ticked.
    [ReducerMethod]
    public static FeatureOrganiseState ReduceLibraryMediaLoaded(FeatureOrganiseState state, ActionLibraryMediaLoaded action)
    {
        return state with { Selection = state.Selection.Keep(action.MediaList.Select(x => x.ID)) };
    }

    // "None" never refers to an item, so it stays; an item that is gone from the list goes.
    private static MetadataFilter Kept(MetadataFilter filter, HashSet<Guid> itemSet)
    {
        return filter.ItemID is { } id && !itemSet.Contains(id) ? MetadataFilter.Unset : filter;
    }

    private static FeatureOrganiseState WithFilter(FeatureOrganiseState state, MetadataKindEnum kind, MetadataFilter filter)
    {
        return kind switch
        {
            MetadataKindEnum.Artist => state with { ArtistFilter = filter },
            MetadataKindEnum.Album => state with { AlbumFilter = filter },
            MetadataKindEnum.Genre => state with { GenreFilter = filter },
            _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(MetadataKindEnum))
        };
    }
}
