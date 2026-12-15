using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public class ServerLibraryStore(IDbContextFactory<ServerDataContext> contextFactory, TimeProvider time) : IServerLibraryStore
{
    private const int SqliteConstraintErrorCode = 19;

    public async Task<LibrarySnapshot> Read(Guid userID, long since, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        // One transaction, so the items are the ones of the revision.
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        long revision = await CurrentRevision(context, userID, cancellationToken);
        List<LibraryItem> itemList = await context.LibraryItem.AsNoTracking()
            .Where(x => x.UserID == userID && x.Revision > since)
            .OrderBy(x => x.ItemID)
            .Select(x => new LibraryItem(x.Kind, x.ItemID, x.Json, x.IsDeleted))
            .ToListAsync(cancellationToken);

        return new(revision, itemList);
    }

    public async Task<PushResult> Push(Guid userID, long baseRevision, IReadOnlyList<LibraryItem> changeList, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        long next = baseRevision + 1;
        if (!await TryAdvance(context, userID, baseRevision, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new(false, await CurrentRevision(context, userID, cancellationToken));
        }

        DateTime now = time.GetUtcNow().UtcDateTime;

        // The last change of an item in one push is the one that counts.
        foreach (LibraryItem change in changeList.GroupBy(x => (x.Kind, x.ItemID)).Select(x => x.Last()))
        {
            TableLibraryItem? row = await context.LibraryItem.FindAsync([userID, change.Kind, change.ItemID], cancellationToken);
            if (row is null)
            {
                row = new() { UserID = userID, Kind = change.Kind, ItemID = change.ItemID };
                context.LibraryItem.Add(row);
            }

            row.Json = change.IsDeleted ? null : change.Json;
            row.IsDeleted = change.IsDeleted;
            row.Revision = next;
            row.TimeModified = now;
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(true, next);
    }

    // Moves the revision on by one, only from the base: of two pushes from the same base, one gets it. A user's first push makes the row.
    private static async Task<bool> TryAdvance(ServerDataContext context, Guid userID, long baseRevision, CancellationToken cancellationToken)
    {
        int affected = await context.LibraryRevision
            .Where(x => x.UserID == userID && x.Revision == baseRevision)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.Revision, baseRevision + 1), cancellationToken);
        if (affected == 1) return true;
        if (baseRevision != 0 || await context.LibraryRevision.AnyAsync(x => x.UserID == userID, cancellationToken)) return false;

        context.LibraryRevision.Add(new() { UserID = userID, Revision = 1 });
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintErrorCode })
        {
            context.ChangeTracker.Clear();
            return false;
        }

        return true;
    }

    private static async Task<long> CurrentRevision(ServerDataContext context, Guid userID, CancellationToken cancellationToken)
    {
        return await context.LibraryRevision.Where(x => x.UserID == userID).Select(x => x.Revision).FirstOrDefaultAsync(cancellationToken);
    }
}
