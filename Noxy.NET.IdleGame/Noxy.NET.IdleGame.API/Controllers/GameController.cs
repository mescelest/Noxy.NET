using Microsoft.AspNetCore.Mvc;
using Noxy.NET.IdleGame.API.Services;
using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.API.Controllers;

// Whose game it is comes from the token alone, never from the request.
[Route("game")]
[ApiController]
public class GameController(GameService service, GameRules rules, GameViewBuilder builder) : UserControllerBase
{
    [HttpGet]
    public Task<ActionResult<GameView>> Get(CancellationToken cancellationToken)
    {
        return Execute(null, cancellationToken);
    }

    [HttpPost("buildings/{id:guid}/upgrade")]
    public Task<ActionResult<GameView>> Upgrade(Guid id, CancellationToken cancellationToken)
    {
        return Execute((game, now) => rules.Upgrade(game, id, now), cancellationToken);
    }

    [HttpPost("workers/{id:guid}/assign")]
    public Task<ActionResult<GameView>> Assign(Guid id, RequestWorkerAssign request, CancellationToken cancellationToken)
    {
        return Execute((game, now) => rules.Assign(game, id, request.BuildingID, now), cancellationToken);
    }

    private async Task<ActionResult<GameView>> Execute(Action<Game, DateTime>? act, CancellationToken cancellationToken)
    {
        (Game game, DateTime now) = await service.Execute(UserID, act, cancellationToken);

        return builder.Build(game, now);
    }
}
