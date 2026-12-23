using Noxy.NET.IdleGame.Contract;

namespace Noxy.NET.IdleGame.Presentation.Features.Game;

public record GameLoadAction;

// The player signed out: nothing of their game stays.
public record GameClearAction;
public record GameUpgradeAction(Guid BuildingID);
public record GameAssignAction(Guid WorkerID, Guid BuildingID);
public record GameReceivedAction(GameView Game, DateTime ReceivedAt);
public record GameFailedAction(string Message, bool IsReadFailure);
