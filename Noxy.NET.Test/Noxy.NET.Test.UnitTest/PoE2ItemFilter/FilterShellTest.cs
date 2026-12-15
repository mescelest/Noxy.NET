using Noxy.NET.PoE2ItemFilter.Presentation.Features.Shells;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Which sidebars are shown at which window width.
// Wide: both sidebars always. Medium: the left one always, the right one slides in over the content. Narrow: the content only, either sidebar slides in over it, one at a time.
public class FilterShellTest
{
    private static FilterShellState StateOf(FilterShellLayoutEnum layout, bool left, bool right)
    {
        return new() { Layout = layout, LeftOpen = left, RightOpen = right };
    }

    private static FilterShellState ToggleLeft(FilterShellState state) => FilterShellReducers.ReduceLeftToggled(state, new());
    private static FilterShellState ToggleRight(FilterShellState state) => FilterShellReducers.ReduceRightToggled(state, new());
    private static FilterShellState ChangeLayout(FilterShellState state, FilterShellLayoutEnum layout) => FilterShellReducers.ReduceLayoutChanged(state, new(layout));

    #region -- Wide --

    [Fact]
    public void Wide_NeitherSidebarCanBeToggled()
    {
        FilterShellState state = StateOf(FilterShellLayoutEnum.Wide, true, true);

        Assert.Equal(state, ToggleLeft(state));
        Assert.Equal(state, ToggleRight(state));
    }

    [Fact]
    public void LayoutChanged_ToWide_ShowsBoth()
    {
        FilterShellState result = ChangeLayout(StateOf(FilterShellLayoutEnum.Narrow, false, false), FilterShellLayoutEnum.Wide);

        Assert.True(result.LeftOpen);
        Assert.True(result.RightOpen);
    }

    #endregion -- Wide --

    #region -- Medium --

    [Fact]
    public void Medium_TheLeftSidebarCannotBeToggled()
    {
        FilterShellState state = StateOf(FilterShellLayoutEnum.Medium, true, false);

        Assert.Equal(state, ToggleLeft(state));
    }

    [Fact]
    public void Medium_TheRightSidebarSlidesInAndOut_AndTheLeftStays()
    {
        FilterShellState opened = ToggleRight(StateOf(FilterShellLayoutEnum.Medium, true, false));

        Assert.True(opened.RightOpen);
        Assert.True(opened.LeftOpen);

        FilterShellState closed = ToggleRight(opened);

        Assert.False(closed.RightOpen);
        Assert.True(closed.LeftOpen);
    }

    [Fact]
    public void LayoutChanged_ToMedium_KeepsTheLeft_AndClosesTheRight()
    {
        FilterShellState result = ChangeLayout(StateOf(FilterShellLayoutEnum.Wide, true, true), FilterShellLayoutEnum.Medium);

        Assert.Equal(FilterShellLayoutEnum.Medium, result.Layout);
        Assert.True(result.LeftOpen);
        Assert.False(result.RightOpen);
    }

    #endregion -- Medium --

    #region -- Narrow --

    [Fact]
    public void Narrow_OpeningLeft_ClosesRight()
    {
        FilterShellState result = ToggleLeft(StateOf(FilterShellLayoutEnum.Narrow, false, true));

        Assert.True(result.LeftOpen);
        Assert.False(result.RightOpen);
    }

    [Fact]
    public void Narrow_OpeningRight_ClosesLeft()
    {
        FilterShellState result = ToggleRight(StateOf(FilterShellLayoutEnum.Narrow, true, false));

        Assert.True(result.RightOpen);
        Assert.False(result.LeftOpen);
    }

    [Fact]
    public void Narrow_ToggleOfTheOpenSidebar_ClosesIt()
    {
        Assert.False(ToggleLeft(StateOf(FilterShellLayoutEnum.Narrow, true, false)).LeftOpen);
        Assert.False(ToggleRight(StateOf(FilterShellLayoutEnum.Narrow, false, true)).RightOpen);
    }

    [Fact]
    public void LayoutChanged_ToNarrow_ClosesBoth()
    {
        FilterShellState result = ChangeLayout(StateOf(FilterShellLayoutEnum.Wide, true, true), FilterShellLayoutEnum.Narrow);

        Assert.False(result.LeftOpen);
        Assert.False(result.RightOpen);
    }

    #endregion -- Narrow --

    #region -- Every layout --

    [Theory]
    [InlineData(FilterShellLayoutEnum.Wide)]
    [InlineData(FilterShellLayoutEnum.Medium)]
    public void WideAndMedium_TheLeftSidebarIsNeverHidden(FilterShellLayoutEnum layout)
    {
        FilterShellState state = StateOf(layout, true, false);

        Assert.True(ToggleLeft(state).LeftOpen);
        Assert.True(ToggleRight(state).LeftOpen);
        Assert.True(ToggleRight(ToggleRight(state)).LeftOpen);
        Assert.True(FilterShellReducers.ReduceNavigated(state, new()).LeftOpen);
    }

    [Theory]
    [InlineData(FilterShellLayoutEnum.Wide, false, false, false)]
    [InlineData(FilterShellLayoutEnum.Medium, false, true, true)]
    [InlineData(FilterShellLayoutEnum.Narrow, true, true, true)]
    public void TheLayoutSaysWhichSidebarsLieOverTheContent_AndWhichToggleButtonsExist(FilterShellLayoutEnum layout, bool isLeftOverlay, bool isRightOverlay, bool hasRightToggle)
    {
        FilterShellState state = StateOf(layout, true, true);

        Assert.Equal(isLeftOverlay, state.IsLeftOverlay);
        Assert.Equal(isRightOverlay, state.IsRightOverlay);
        Assert.Equal(isLeftOverlay, state.HasLeftToggle);
        Assert.Equal(hasRightToggle, state.HasRightToggle);
    }

    [Fact]
    public void TheScrimShowsOnlyWhileASidebarThatLiesOverTheContentIsOpen()
    {
        Assert.False(StateOf(FilterShellLayoutEnum.Wide, true, true).IsScrimShown);

        Assert.False(StateOf(FilterShellLayoutEnum.Medium, true, false).IsScrimShown);
        Assert.True(StateOf(FilterShellLayoutEnum.Medium, true, true).IsScrimShown);

        Assert.False(StateOf(FilterShellLayoutEnum.Narrow, false, false).IsScrimShown);
        Assert.True(StateOf(FilterShellLayoutEnum.Narrow, true, false).IsScrimShown);
        Assert.True(StateOf(FilterShellLayoutEnum.Narrow, false, true).IsScrimShown);
    }

    #endregion -- Every layout --

    #region -- Navigation --

    [Fact]
    public void Navigated_Narrow_ClosesTheLeftSidebar_SoThePageThatWasChosenShows()
    {
        FilterShellState result = FilterShellReducers.ReduceNavigated(StateOf(FilterShellLayoutEnum.Narrow, true, false), new());

        Assert.False(result.LeftOpen);
    }

    [Theory]
    [InlineData(FilterShellLayoutEnum.Wide)]
    [InlineData(FilterShellLayoutEnum.Medium)]
    public void Navigated_WhereTheLeftSidebarIsAlwaysShown_LeavesItOpen(FilterShellLayoutEnum layout)
    {
        FilterShellState result = FilterShellReducers.ReduceNavigated(StateOf(layout, true, false), new());

        Assert.True(result.LeftOpen);
    }

    [Fact]
    public void Navigated_LeavesTheRightSidebarAlone()
    {
        FilterShellState result = FilterShellReducers.ReduceNavigated(StateOf(FilterShellLayoutEnum.Medium, true, true), new());

        Assert.True(result.RightOpen);
    }

    #endregion -- Navigation --
}
