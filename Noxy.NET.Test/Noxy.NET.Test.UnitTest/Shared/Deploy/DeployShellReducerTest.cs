using Noxy.NET.Deploy.Presentation.Features.Shell;

namespace Noxy.NET.Test.Shared.Deploy;

public class DeployShellReducerTest
{
    private static DeployShellState Narrow(bool open) => new() { Layout = DeployShellLayoutEnum.Narrow, LeftOpen = open };

    [Fact]
    public void LayoutChanged_ToWide_ShowsTheSidebar() =>
        Assert.True(DeployShellReducers.ReduceLayoutChanged(Narrow(false), new(DeployShellLayoutEnum.Wide)).LeftOpen);

    [Fact]
    public void LayoutChanged_ToNarrow_HidesTheSidebar() =>
        Assert.False(DeployShellReducers.ReduceLayoutChanged(new(), new(DeployShellLayoutEnum.Narrow)).LeftOpen);

    [Fact]
    public void LeftToggled_Wide_ChangesNothing()
    {
        DeployShellState state = new();

        Assert.Equal(state, DeployShellReducers.ReduceLeftToggled(state, new()));
    }

    [Fact]
    public void LeftToggled_Narrow_Toggles() => Assert.True(DeployShellReducers.ReduceLeftToggled(Narrow(false), new()).LeftOpen);

    [Fact]
    public void Scrim_OnlyForAnOpenSidebarOverTheContent()
    {
        Assert.True(Narrow(true).IsScrimShown);
        Assert.False(Narrow(false).IsScrimShown);
        Assert.False(new DeployShellState().IsScrimShown);
    }

    [Fact]
    public void Navigated_ClosesAnOverlaySidebar_ButNotABesideOne()
    {
        Assert.False(DeployShellReducers.ReduceNavigated(Narrow(true), new()).LeftOpen);
        Assert.True(DeployShellReducers.ReduceNavigated(new(), new()).LeftOpen);
    }
}
