using Fluxor;

namespace Noxy.NET.MediaPlayer.Presentation.Features.PlayerTimer;

public static class FeaturePlayerTimerReducers
{
    [ReducerMethod]
    public static FeaturePlayerTimerState ReduceSet(FeaturePlayerTimerState _, ActionPlayerTimerModeSet action)
    {
        return new() { ShowRemaining = action.ShowRemaining };
    }

    [ReducerMethod]
    public static FeaturePlayerTimerState ReduceRestored(FeaturePlayerTimerState _, ActionPlayerTimerModeRestored action)
    {
        return new() { ShowRemaining = action.ShowRemaining };
    }
}
