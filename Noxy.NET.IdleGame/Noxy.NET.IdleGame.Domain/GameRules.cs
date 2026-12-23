using Noxy.NET.IdleGame.Contract;

namespace Noxy.NET.IdleGame.Domain;

public class GameRules(GameContent content)
{
    private const int MaximumLevel = 1;

    private readonly TimeSpan _buildingCycle = TimeSpan.FromSeconds(content.BuildingCycleSeconds);
    private readonly TimeSpan _workerCycle = TimeSpan.FromSeconds(content.WorkerCycleSeconds);

    public static int WorkerSlotCount(GameBuilding building) => building.Level;

    public static bool CanUpgrade(GameBuilding building) => building.Level < MaximumLevel;

    public Game Create(Guid userID)
    {
        Guid gameID = Guid.NewGuid();

        return new()
        {
            ID = gameID,
            UserID = userID,
            BuildingList = [new() { ID = Guid.NewGuid(), GameID = gameID }],
            WorkerList = [new() { ID = Guid.NewGuid(), GameID = gameID }]
        };
    }

    public void Settle(Game game, DateTime now)
    {
        foreach (GameBuilding building in game.BuildingList) building.CycleStarted = Collect(game, building.CycleStarted, now, _buildingCycle, content.BuildingCycleGold);
        foreach (GameWorker worker in game.WorkerList) worker.CycleStarted = Collect(game, worker.CycleStarted, now, _workerCycle, content.WorkerCycleGold);
    }

    public void Upgrade(Game game, Guid buildingID, DateTime now)
    {
        GameBuilding building = FindBuilding(game, buildingID);
        if (!CanUpgrade(building)) throw new GameRefusedException(GameRefusalEnum.MaximumReached);

        building.Level++;
        building.CycleStarted = now;
    }

    public void Assign(Game game, Guid workerID, Guid buildingID, DateTime now)
    {
        GameWorker worker = game.WorkerList.FirstOrDefault(x => x.ID == workerID) ?? throw new GameRefusedException(GameRefusalEnum.NotFound);
        GameBuilding building = FindBuilding(game, buildingID);
        // Staying where they are keeps the cycle they are in.
        if (worker.BuildingID == buildingID) return;
        if (game.WorkerList.Count(x => x.BuildingID == buildingID) >= WorkerSlotCount(building)) throw new GameRefusedException(GameRefusalEnum.NoSuchSlot);

        worker.BuildingID = buildingID;
        worker.CycleStarted = now;
    }

    private static GameBuilding FindBuilding(Game game, Guid id)
    {
        return game.BuildingList.FirstOrDefault(x => x.ID == id) ?? throw new GameRefusedException(GameRefusalEnum.NotFound);
    }

    // Pays every cycle finished since the start, and returns the start of the unfinished one.
    private static DateTime? Collect(Game game, DateTime? started, DateTime now, TimeSpan cycle, long goldPerCycle)
    {
        if (started is not { } from) return null;

        long completed = (now - from).Ticks / cycle.Ticks;
        if (completed <= 0) return from;

        game.Gold = (long)Int128.Min((Int128)completed * goldPerCycle + game.Gold, long.MaxValue);

        return from + TimeSpan.FromTicks(completed * cycle.Ticks);
    }
}
