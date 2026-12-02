using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Search;

public static class FeatureSearchReducers
{
    [ReducerMethod]
    public static FeatureSearchState ReduceBoxOpened(FeatureSearchState state, ActionSearchBoxOpened _)
    {
        return state with { IsBoxOpen = true };
    }

    [ReducerMethod]
    public static FeatureSearchState ReduceBoxClosed(FeatureSearchState state, ActionSearchBoxClosed _)
    {
        return state with { IsBoxOpen = false };
    }

    [ReducerMethod]
    public static FeatureSearchState ReduceTabAdded(FeatureSearchState state, ActionSearchTabAdded action)
    {
        SearchTab tab = new(Guid.CreateVersion7(), action.Query);

        return state with { TabList = [.. state.TabList, tab], SelectedTabID = tab.ID };
    }

    // The selected tab that is closed gives the selection to the next tab, or the previous one when it was the last; a tab that is not selected leaves the selection alone.
    [ReducerMethod]
    public static FeatureSearchState ReduceTabClosed(FeatureSearchState state, ActionSearchTabClosed action)
    {
        int index = state.TabList.FindIndex(x => x.ID == action.ID);
        if (index < 0) return state;

        List<SearchTab> tabList = [.. state.TabList.Where(x => x.ID != action.ID)];
        Guid? selected = state.SelectedTabID;
        if (selected == action.ID) selected = tabList.Count == 0 ? null : tabList[Math.Min(index, tabList.Count - 1)].ID;

        return state with { TabList = tabList, SelectedTabID = selected };
    }

    // An ID that is not a tab is ignored.
    [ReducerMethod]
    public static FeatureSearchState ReduceTabSelected(FeatureSearchState state, ActionSearchTabSelected action)
    {
        return state.TabList.Any(x => x.ID == action.ID) ? state with { SelectedTabID = action.ID } : state;
    }

    [ReducerMethod]
    public static FeatureSearchState ReduceTabQueryChanged(FeatureSearchState state, ActionSearchTabQueryChanged action)
    {
        return state with { TabList = [.. state.TabList.Select(x => x.ID == action.ID ? x with { Query = action.Query } : x)] };
    }
}
