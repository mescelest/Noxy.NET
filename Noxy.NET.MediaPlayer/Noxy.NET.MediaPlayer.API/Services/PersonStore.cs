using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Persistence;

namespace Noxy.NET.MediaPlayer.API.Services;

/// <summary>Keeps a row for everyone let in, so what they own has something to hang from.</summary>
public class PersonStore(IDbContextFactory<DataContext> contextFactory, TimeProvider time) : IPersonStore
{
    public async Task Remember(Guid userID, string email, CancellationToken cancellationToken = default)
    {
        await using DataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (await context.User.Where(x => x.ID == userID).ExecuteUpdateAsync(x => x.SetProperty(e => e.Email, email), cancellationToken) == 1) return;

        context.User.Add(new() { ID = userID, Email = email, TimeCreated = time.GetUtcNow().UtcDateTime });
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two first requests at once: the other one made the row. Anything else leaves no row, and is a fault.
            context.ChangeTracker.Clear();
            if (!await context.User.AnyAsync(x => x.ID == userID, cancellationToken)) throw;
        }
    }
}
