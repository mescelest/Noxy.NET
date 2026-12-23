using Noxy.NET.IdleGame.Contract;

namespace Noxy.NET.Test.IdleGame;

public sealed class FakeGameServer : IGameServer
{
    public GameView View { get; set; } = new(0, [], []);

    // What the next change fails with; reading still works.
    public RemoteException? ChangeFailure { get; set; }

    public RemoteException? ReadFailure { get; set; }

    // Runs while the server is being asked, for what happens in the meantime.
    public Action? Meanwhile { get; set; }

    public Task<GameView> Read()
    {
        Meanwhile?.Invoke();

        return ReadFailure is null ? Task.FromResult(View) : Task.FromException<GameView>(ReadFailure);
    }

    public Task<GameView> Upgrade(Guid buildingID) => Change();

    public Task<GameView> Assign(Guid workerID, Guid buildingID) => Change();

    private Task<GameView> Change() => ChangeFailure is null ? Task.FromResult(View) : Task.FromException<GameView>(ChangeFailure);
}
