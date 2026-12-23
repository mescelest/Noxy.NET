namespace Noxy.NET.IdleGame.Contract;

public record GameView(long Gold, IReadOnlyList<BuildingView> BuildingList, IReadOnlyList<WorkerView> WorkerList);
