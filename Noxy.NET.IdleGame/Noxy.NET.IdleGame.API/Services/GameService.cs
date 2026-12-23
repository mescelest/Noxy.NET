using Microsoft.EntityFrameworkCore;
using Noxy.NET.IdleGame.Domain;
using Noxy.NET.IdleGame.ServerPersistence;

namespace Noxy.NET.IdleGame.API.Services;

public class GameService(IDbContextFactory<ServerDataContext> contextFactory, GameRules rules, TimeProvider time)
{
    private const int MaximumAttempts = 5;

    // Loads or creates the player's game, settles it, applies the action and saves. When another request saved first, it starts over from what that one left.
    public async Task<(Game Game, DateTime Now)> Execute(Guid userID, Action<Game, DateTime>? act, CancellationToken cancellationToken)
    {
        for (int attempt = 1;; attempt++)
        {
            await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
            Game? game = await context.Game.Include(x => x.BuildingList).Include(x => x.WorkerList).FirstOrDefaultAsync(x => x.UserID == userID, cancellationToken);
            if (game is null)
            {
                game = rules.Create(userID);
                context.Game.Add(game);
            }

            DateTime now = time.GetUtcNow().UtcDateTime;
            rules.Settle(game, now);
            act?.Invoke(game, now);

            try
            {
                // Any change raises the version, so that two changes to one game can never both be saved.
                if (context.ChangeTracker.HasChanges()) game.Version++;
                await context.SaveChangesAsync(cancellationToken);

                return (game, now);
            }
            // A concurrent save of the same game, or a concurrent creation of it (the player's ID is unique).
            catch (DbUpdateException) when (attempt < MaximumAttempts) { }
        }
    }
}
