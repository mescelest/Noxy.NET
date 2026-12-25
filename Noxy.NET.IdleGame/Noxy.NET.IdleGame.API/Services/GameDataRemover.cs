using Microsoft.EntityFrameworkCore;
using Noxy.NET.IdleGame.ServerPersistence;

namespace Noxy.NET.IdleGame.API.Services;

/// <summary>What the game holds about a person is their game.</summary>
public class GameDataRemover(IDbContextFactory<ServerDataContext> contextFactory) : IAccountDataRemover
{
    public async Task Remove(Guid userID, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        // The buildings and workers go with it.
        await context.Game.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
    }
}
