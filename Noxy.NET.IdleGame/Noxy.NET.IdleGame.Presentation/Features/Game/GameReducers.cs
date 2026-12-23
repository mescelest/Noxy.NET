using Fluxor;

namespace Noxy.NET.IdleGame.Presentation.Features.Game;

public static class GameReducers
{
    [ReducerMethod]
    public static GameState Reduce(GameState state, GameUpgradeAction action) => state with { IsBusy = true, Error = null };

    [ReducerMethod]
    public static GameState Reduce(GameState state, GameAssignAction action) => state with { IsBusy = true, Error = null };

    [ReducerMethod]
    public static GameState Reduce(GameState state, GameReceivedAction action)
    {
        return state with
        {
            Game = action.Game,
            ReceivedAt = action.ReceivedAt,
            IsBusy = false,
            IsReadFailure = false,
            // A failed read is over once one succeeds; a refusal stays until the next thing is asked.
            Error = state.IsReadFailure ? null : state.Error
        };
    }

    [ReducerMethod]
    public static GameState Reduce(GameState state, GameFailedAction action) => state with { IsBusy = false, IsReadFailure = action.IsReadFailure, Error = action.Message };

    [ReducerMethod]
    public static GameState Reduce(GameState state, GameClearAction action) => new();
}
