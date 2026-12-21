using System.ComponentModel;
using Fluxor;

namespace Noxy.NET.Deploy.Presentation.Features.Shell;

// How wide the window is, as the breakpoints of the host report it.
public enum DeployShellLayoutEnum
{
    // The sidebar beside the main area, always.
    Wide,

    // The main area only; the sidebar slides in over it.
    Narrow
}

// What the window shows around the pages: the sidebar.
[FeatureState]
public record DeployShellState
{
    public DeployShellLayoutEnum Layout { get; init; } = DeployShellLayoutEnum.Wide;
    public bool LeftOpen { get; init; } = true;

    // A sidebar that lies over the content can be opened and closed; one that does not is always shown.
    public bool IsLeftOverlay => Layout == DeployShellLayoutEnum.Narrow;

    // The rest of the window is dimmed, and a click on it closes the sidebar, while it lies over the content.
    public bool IsScrimShown => IsLeftOverlay && LeftOpen;
}

public record ShellLayoutChangedAction(DeployShellLayoutEnum Layout);
public record ShellLeftToggledAction;

// The page changed: a sidebar over the content has done its work.
public record ShellNavigatedAction;

public static class DeployShellReducers
{
    [ReducerMethod]
    public static DeployShellState ReduceLayoutChanged(DeployShellState state, ShellLayoutChangedAction action)
    {
        return action.Layout switch
        {
            DeployShellLayoutEnum.Wide => state with { Layout = action.Layout, LeftOpen = true },
            DeployShellLayoutEnum.Narrow => state with { Layout = action.Layout, LeftOpen = false },
            _ => throw new InvalidEnumArgumentException(nameof(action), (int)action.Layout, typeof(DeployShellLayoutEnum))
        };
    }

    [ReducerMethod]
    public static DeployShellState ReduceLeftToggled(DeployShellState state, ShellLeftToggledAction action) =>
        state.IsLeftOverlay ? state with { LeftOpen = !state.LeftOpen } : state;

    [ReducerMethod]
    public static DeployShellState ReduceNavigated(DeployShellState state, ShellNavigatedAction action) =>
        state.IsLeftOverlay ? state with { LeftOpen = false } : state;
}
