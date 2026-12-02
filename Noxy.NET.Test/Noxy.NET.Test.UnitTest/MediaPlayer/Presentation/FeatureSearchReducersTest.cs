using Noxy.NET.MediaPlayer.Presentation.Features.Search;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FeatureSearchReducersTest
{
    [Fact]
    public void BoxOpened_SetsIsBoxOpen()
    {
        FeatureSearchState state = FeatureSearchReducers.ReduceBoxOpened(new(), new());

        Assert.True(state.IsBoxOpen);
    }

    [Fact]
    public void BoxOpened_WhenAlreadyOpen_StaysOpen()
    {
        FeatureSearchState state = FeatureSearchReducers.ReduceBoxOpened(new() { IsBoxOpen = true }, new());

        Assert.True(state.IsBoxOpen);
    }

    [Fact]
    public void BoxClosed_ClearsIt()
    {
        FeatureSearchState state = FeatureSearchReducers.ReduceBoxClosed(new() { IsBoxOpen = true }, new());

        Assert.False(state.IsBoxOpen);
    }

    [Fact]
    public void BoxOpenedAndClosed_KeepTheTabs()
    {
        FeatureSearchState state = new() { TabList = [new(Guid.CreateVersion7(), "moon")] };

        Assert.Single(FeatureSearchReducers.ReduceBoxOpened(state, new()).TabList);
        Assert.Single(FeatureSearchReducers.ReduceBoxClosed(state, new()).TabList);
    }

    private static FeatureSearchState StateOf(out List<SearchTab> tabList, int selected = 0)
    {
        tabList = [new(Guid.CreateVersion7(), "a"), new(Guid.CreateVersion7(), "b"), new(Guid.CreateVersion7(), "c")];

        return new() { TabList = tabList, SelectedTabID = selected < 0 ? null : tabList[selected].ID };
    }

    [Fact]
    public void TabAdded_AppendsAndSelects()
    {
        FeatureSearchState state = StateOf(out List<SearchTab> tabList);

        FeatureSearchState result = FeatureSearchReducers.ReduceTabAdded(state, new("moon"));

        Assert.Equal(4, result.TabList.Count);
        Assert.Equal(tabList, result.TabList.Take(3));
        Assert.Equal("moon", result.TabList[3].Query);
        Assert.Equal(result.TabList[3].ID, result.SelectedTabID);
    }

    [Fact]
    public void TabClosed_Selected_SelectsNextThenPrevious()
    {
        FeatureSearchState state = StateOf(out List<SearchTab> tabList, 1);

        FeatureSearchState afterMiddle = FeatureSearchReducers.ReduceTabClosed(state, new(tabList[1].ID));
        Assert.Equal([tabList[0], tabList[2]], afterMiddle.TabList);
        Assert.Equal(tabList[2].ID, afterMiddle.SelectedTabID);

        FeatureSearchState last = StateOf(out List<SearchTab> lastList, 2);
        FeatureSearchState afterLast = FeatureSearchReducers.ReduceTabClosed(last, new(lastList[2].ID));
        Assert.Equal(lastList[1].ID, afterLast.SelectedTabID);
    }

    [Fact]
    public void TabClosed_LastTab_LeavesNoSelection()
    {
        SearchTab only = new(Guid.CreateVersion7(), "a");

        FeatureSearchState result = FeatureSearchReducers.ReduceTabClosed(new() { TabList = [only], SelectedTabID = only.ID }, new(only.ID));

        Assert.Empty(result.TabList);
        Assert.Null(result.SelectedTabID);
    }

    [Fact]
    public void TabClosed_NotSelected_KeepsSelection()
    {
        FeatureSearchState state = StateOf(out List<SearchTab> tabList, 0);

        FeatureSearchState result = FeatureSearchReducers.ReduceTabClosed(state, new(tabList[2].ID));

        Assert.Equal(2, result.TabList.Count);
        Assert.Equal(tabList[0].ID, result.SelectedTabID);
    }

    [Fact]
    public void TabClosed_UnknownID_ChangesNothing()
    {
        FeatureSearchState state = StateOf(out List<SearchTab> tabList);

        FeatureSearchState result = FeatureSearchReducers.ReduceTabClosed(state, new(Guid.CreateVersion7()));

        Assert.Equal(tabList, result.TabList);
        Assert.Equal(tabList[0].ID, result.SelectedTabID);
    }

    [Fact]
    public void TabQueryChanged_ChangesOnlyThatTab()
    {
        FeatureSearchState state = StateOf(out List<SearchTab> tabList);

        FeatureSearchState result = FeatureSearchReducers.ReduceTabQueryChanged(state, new(tabList[1].ID, "new"));

        Assert.Equal([tabList[0], tabList[1] with { Query = "new" }, tabList[2]], result.TabList);
        Assert.Equal(tabList[0].ID, result.SelectedTabID);
    }

    [Fact]
    public void TabSelected_SelectsThatTab()
    {
        FeatureSearchState state = StateOf(out List<SearchTab> tabList);

        Assert.Equal(tabList[2].ID, FeatureSearchReducers.ReduceTabSelected(state, new(tabList[2].ID)).SelectedTabID);
    }

    [Fact]
    public void TabSelected_UnknownID_IsIgnored()
    {
        FeatureSearchState state = StateOf(out List<SearchTab> tabList);

        Assert.Equal(tabList[0].ID, FeatureSearchReducers.ReduceTabSelected(state, new(Guid.CreateVersion7())).SelectedTabID);
    }
}
