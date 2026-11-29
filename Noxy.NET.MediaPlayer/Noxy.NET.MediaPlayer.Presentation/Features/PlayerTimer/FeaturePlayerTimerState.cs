using Fluxor;

namespace Noxy.NET.MediaPlayer.Presentation.Features.PlayerTimer;

// The choice of the timer of the player bar on this device: the time played (at first) or the time left.
[FeatureState]
public record FeaturePlayerTimerState
{
    public bool ShowRemaining { get; init; }
}
