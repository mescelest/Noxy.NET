using System.ComponentModel;
using Fluxor;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Shells;

// How wide the window is, as the breakpoints of the host report it.
public enum FilterShellLayoutEnum
{
    // Both sidebars beside the main area, always.
    Wide,

    // The left sidebar beside the main area, always; the right one slides in over it.
    Medium,

    // The main area only; either sidebar slides in over it, one at a time.
    Narrow
}

// What the window shows around the pages: which sidebars are open.
[FeatureState]
public record FilterShellState
{
    public FilterShellLayoutEnum Layout { get; init; } = FilterShellLayoutEnum.Wide;
    public bool LeftOpen { get; init; } = true;
    public bool RightOpen { get; init; } = true;

    // A sidebar that lies over the content can be opened and closed; one that does not is always shown.
    public bool IsLeftOverlay => Layout == FilterShellLayoutEnum.Narrow;
    public bool IsRightOverlay => Layout != FilterShellLayoutEnum.Wide;

    public bool HasLeftToggle => IsLeftOverlay;
    public bool HasRightToggle => IsRightOverlay;

    // The rest of the window is dimmed, and a click on it closes the sidebar, while one that lies over the content is open.
    public bool IsScrimShown => (IsLeftOverlay && LeftOpen) || (IsRightOverlay && RightOpen);
}

public record ShellLayoutChangedAction(FilterShellLayoutEnum Layout);
public record ShellLeftToggledAction;
public record ShellRightToggledAction;

// The page changed: a sidebar over the content has done its work, and makes room for the page that was chosen.
public record ShellNavigatedAction;

public static class FilterShellReducers
{
    [ReducerMethod]
    public static FilterShellState ReduceLayoutChanged(FilterShellState state, ShellLayoutChangedAction action)
    {
        return action.Layout switch
        {
            FilterShellLayoutEnum.Wide => state with { Layout = action.Layout, LeftOpen = true, RightOpen = true },
            FilterShellLayoutEnum.Medium => state with { Layout = action.Layout, LeftOpen = true, RightOpen = false },
            FilterShellLayoutEnum.Narrow => state with { Layout = action.Layout, LeftOpen = false, RightOpen = false },
            _ => throw new InvalidEnumArgumentException(nameof(action), (int)action.Layout, typeof(FilterShellLayoutEnum))
        };
    }

    // Only a sidebar over the content is toggled; opening it closes the other one that lies over the content.
    [ReducerMethod]
    public static FilterShellState ReduceLeftToggled(FilterShellState state, ShellLeftToggledAction action)
    {
        if (!state.IsLeftOverlay) return state;

        bool open = !state.LeftOpen;
        return state with { LeftOpen = open, RightOpen = state.RightOpen && !open };
    }

    [ReducerMethod]
    public static FilterShellState ReduceRightToggled(FilterShellState state, ShellRightToggledAction action)
    {
        if (!state.IsRightOverlay) return state;

        bool open = !state.RightOpen;
        return state with { RightOpen = open, LeftOpen = state.LeftOpen && !(open && state.IsLeftOverlay) };
    }

    [ReducerMethod]
    public static FilterShellState ReduceNavigated(FilterShellState state, ShellNavigatedAction action)
    {
        return state.IsLeftOverlay ? state with { LeftOpen = false } : state;
    }
}
