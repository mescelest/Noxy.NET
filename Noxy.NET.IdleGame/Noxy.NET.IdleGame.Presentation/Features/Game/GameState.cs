using Fluxor;
using Noxy.NET.IdleGame.Contract;

namespace Noxy.NET.IdleGame.Presentation.Features.Game;

[FeatureState]
public sealed record GameState
{
    // What the server last said. It is kept when the server cannot be asked.
    public GameView? Game { get; init; }

    public DateTime ReceivedAt { get; init; }

    // While a change is on its way.
    public bool IsBusy { get; init; }

    // The error is that the game could not be read, so what is on screen may be old. A good read ends it.
    public bool IsReadFailure { get; init; }
    public string? Error { get; init; }
}
