using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.API.Services;

public class GameViewBuilder(GameContent content)
{
    public GameView Build(Game game, DateTime now)
    {
        return new(game.Gold, [.. game.BuildingList.Select(x => Building(x, now))], [.. game.WorkerList.Select(x => Worker(x, now))]);
    }

    private BuildingView Building(GameBuilding building, DateTime now)
    {
        CycleView? cycle = Cycle(building.CycleStarted, now, content.BuildingCycleSeconds, content.BuildingCycleGold);

        return new(building.ID, building.X, building.Y, building.Level, cycle, GameRules.CanUpgrade(building), GameRules.WorkerSlotCount(building));
    }

    private WorkerView Worker(GameWorker worker, DateTime now)
    {
        return new(worker.ID, worker.BuildingID, Cycle(worker.CycleStarted, now, content.WorkerCycleSeconds, content.WorkerCycleGold));
    }

    // A clock that went back leaves the start ahead of now: the cycle has then not come anywhere.
    private static CycleView? Cycle(DateTime? started, DateTime now, double seconds, long gold)
    {
        return started is { } from ? new(seconds, Math.Max(0, (now - from).TotalSeconds), gold) : null;
    }
}
