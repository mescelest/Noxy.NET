namespace Noxy.NET.IdleGame.Contract;

public record BuildingView(Guid ID, int X, int Y, int Level, CycleView? Cycle, bool CanUpgrade, int WorkerSlotCount);
