namespace Noxy.NET.IdleGame.Contract;

// The signed-in player's game. Every call throws RemoteException when it could not be done.
public interface IGameServer
{
    Task<GameView> Read();

    Task<GameView> Upgrade(Guid buildingID);

    Task<GameView> Assign(Guid workerID, Guid buildingID);
}
