using Fluxor;
using Noxy.NET.IdleGame.Contract;
using Noxy.NET.Shared.Client;

namespace Noxy.NET.IdleGame.Presentation.Features.Game;

public class GameEffects
{
    private readonly IGameServer _server;
    private readonly ISessionService _session;
    private readonly TimeProvider _time;

    // Grows with every sign out, which is what ends a player's answers.
    private int _playerNumber;

    public GameEffects(IGameServer server, ISessionService session, TimeProvider time)
    {
        (_server, _session, _time) = (server, session, time);
        session.Changed += () =>
        {
            if (!_session.HasSession) _playerNumber++;
        };
    }

    [EffectMethod]
    public async Task HandleLoad(GameLoadAction action, IDispatcher dispatcher)
    {
        int player = _playerNumber;
        try
        {
            await Receive(dispatcher, player, _server.Read);
        }
        catch (RemoteException exception)
        {
            Fail(dispatcher, player, exception.Message, true);
        }
    }

    [EffectMethod]
    public Task HandleUpgrade(GameUpgradeAction action, IDispatcher dispatcher)
    {
        return Change(dispatcher, () => _server.Upgrade(action.BuildingID));
    }

    [EffectMethod]
    public Task HandleAssign(GameAssignAction action, IDispatcher dispatcher)
    {
        return Change(dispatcher, () => _server.Assign(action.WorkerID, action.BuildingID));
    }

    // A refused change means the screen was behind: it is read again before the refusal is said.
    private async Task Change(IDispatcher dispatcher, Func<Task<GameView>> ask)
    {
        int player = _playerNumber;
        try
        {
            await Receive(dispatcher, player, ask);
        }
        catch (RemoteException refused)
        {
            if (!refused.IsUnreachable)
            {
                try
                {
                    await Receive(dispatcher, player, _server.Read);
                }
                catch (RemoteException)
                {
                    // The first failure is the one to tell.
                }
            }

            Fail(dispatcher, player, refused.Message, refused.IsUnreachable);
        }
    }

    // An answer that arrives after the player signed out is not the next one's to see.
    private async Task Receive(IDispatcher dispatcher, int player, Func<Task<GameView>> ask)
    {
        GameView game = await ask();
        if (player == _playerNumber) dispatcher.Dispatch(new GameReceivedAction(game, _time.GetUtcNow().UtcDateTime));
    }

    private void Fail(IDispatcher dispatcher, int player, string message, bool isReadFailure)
    {
        if (player == _playerNumber) dispatcher.Dispatch(new GameFailedAction(message, isReadFailure));
    }
}
