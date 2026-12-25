using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Noxy.NET.PoE2ItemFilter.ServerPersistence;

namespace Noxy.NET.PoE2ItemFilter.API.Services;

/// <summary>Everything the server holds of one person: their library and what they published.</summary>
public class LibraryDataRemover(IDbContextFactory<ServerDataContext> contextFactory) : IAccountDataRemover
{
    public async Task Remove(Guid userID, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        await context.PublicationVersion.Where(x => context.Publication.Any(p => p.ID == x.PublicationID && p.OwnerID == userID)).ExecuteDeleteAsync(cancellationToken);
        await context.Publication.Where(x => x.OwnerID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.Publisher.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.LibraryItem.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.LibraryRevision.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
