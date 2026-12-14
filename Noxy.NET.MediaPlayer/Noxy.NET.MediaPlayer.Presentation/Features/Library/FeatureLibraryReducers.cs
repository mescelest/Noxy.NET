using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Library;

public static class FeatureLibraryReducers
{
    [ReducerMethod]
    public static FeatureLibraryState ReduceMediaLoaded(FeatureLibraryState state, ActionLibraryMediaLoaded action)
    {
        // A media file that left the library cannot stay ticked.
        return Rebuild(state with { MediaList = action.MediaList, Selection = state.Selection.Keep(action.MediaList.Select(x => x.ID)) });
    }

    [ReducerMethod]
    public static FeatureLibraryState ReduceStateLoaded(FeatureLibraryState state, ActionLibraryStateLoaded action)
    {
        Dictionary<Guid, FileSyncStateEnum> stateMap = action.StateList.ToDictionary(x => x.MediaFileID, x => x.State);
        bool isSame = stateMap.Count == state.StateMap.Count && stateMap.All(x => state.StateMap.TryGetValue(x.Key, out FileSyncStateEnum held) && held == x.Value);

        return isSame ? state : state with { StateMap = stateMap };
    }

    [ReducerMethod]
    public static FeatureLibraryState ReduceOutdatedLoaded(FeatureLibraryState state, ActionLibraryOutdatedLoaded action)
    {
        return state.OutdatedSet.SetEquals(action.IDList) ? state : state with { OutdatedSet = [.. action.IDList] };
    }

    [ReducerMethod]
    public static FeatureLibraryState ReduceSearchChanged(FeatureLibraryState state, ActionLibrarySearchChanged action)
    {
        return Rebuild(state with { Search = action.Search });
    }

    // The same sort again reverses it; a new sort starts ascending.
    [ReducerMethod]
    public static FeatureLibraryState ReduceSortChanged(FeatureLibraryState state, ActionLibrarySortChanged action)
    {
        return Rebuild(state with { Sort = action.Sort, Descending = action.Sort == state.Sort && !state.Descending });
    }

    [ReducerMethod]
    public static FeatureLibraryState ReduceSelectionToggled(FeatureLibraryState state, ActionLibrarySelectionToggled action)
    {
        return state with { Selection = state.Selection.Toggle(action.MediaFileID) };
    }

    // Select all ticks the rows that match the search; when they are all ticked already it unticks them. A hidden row is never touched.
    [ReducerMethod]
    public static FeatureLibraryState ReduceVisibleSelected(FeatureLibraryState state, ActionLibraryVisibleSelected action)
    {
        return state with { Selection = state.Selection.ToggleAll(state.VisibleIDList) };
    }

    [ReducerMethod]
    public static FeatureLibraryState ReduceSelectionCleared(FeatureLibraryState state, ActionLibrarySelectionCleared action)
    {
        return state with { Selection = state.Selection.Clear() };
    }

    private static FeatureLibraryState Rebuild(FeatureLibraryState state)
    {
        return state with { VisibleList = state.MediaList.Filter(state.Search).Sort(state.Sort, state.Descending) };
    }
}
