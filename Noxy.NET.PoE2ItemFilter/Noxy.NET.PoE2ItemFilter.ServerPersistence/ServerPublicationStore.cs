using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public class ServerPublicationStore(IDbContextFactory<ServerDataContext> contextFactory, TimeProvider time) : IPublicationStore
{
    private const int SqliteConstraintErrorCode = 19;
    private const int SearchPageSize = 50;

    public async Task<string?> GetPublisherName(Guid userID, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.Publisher.Where(x => x.UserID == userID).Select(x => x.Name).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> SetPublisherName(Guid userID, string name, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        string normalized = name.ToUpperInvariant();
        if (await context.Publisher.AnyAsync(x => x.NameNormalized == normalized && x.UserID != userID, cancellationToken)) return false;

        TablePublisher? row = await context.Publisher.FindAsync([userID], cancellationToken);
        if (row is null)
        {
            context.Publisher.Add(new() { UserID = userID, Name = name, NameNormalized = normalized });
        }
        else
        {
            row.Name = name;
            row.NameNormalized = normalized;
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsConstraint(exception))
        {
            return false;
        }

        return true;
    }

    public async Task<PublicationPublishResult> Publish(Guid userID, PublicationPublish publish, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        string? publisherName = await context.Publisher.Where(x => x.UserID == userID).Select(x => x.Name).FirstOrDefaultAsync(cancellationToken);
        if (publisherName is null) return Refused(PublicationPublishStatusEnum.NoPublisherName);

        DateTime now = time.GetUtcNow().UtcDateTime;
        Guid id;
        int number;

        if (publish.PublicationID is null)
        {
            if (await context.Publication.AnyAsync(x => x.OwnerID == userID && x.Kind == publish.Kind && x.RootID == publish.RootID, cancellationToken)) return Refused(PublicationPublishStatusEnum.AlreadyPublished);

            id = Guid.CreateVersion7();
            number = 1;
            context.Publication.Add(new() { ID = id, OwnerID = userID, Kind = publish.Kind, RootID = publish.RootID, Name = publish.Name, LatestVersion = number, TimePublished = now });
        }
        else
        {
            TablePublication? row = await context.Publication.AsNoTracking().FirstOrDefaultAsync(x => x.ID == publish.PublicationID, cancellationToken);
            if (row is null || row.OwnerID != userID) return Refused(PublicationPublishStatusEnum.NotFound);
            if (row.Kind != publish.Kind || row.RootID != publish.RootID) return Refused(PublicationPublishStatusEnum.RootChanged);

            id = row.ID;
            number = publish.BaseVersion + 1;

            // Moves the version on only from the base: of two publishes from the same one, one gets it.
            int affected = await context.Publication
                .Where(x => x.ID == id && x.LatestVersion == publish.BaseVersion)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(e => e.LatestVersion, number)
                    .SetProperty(e => e.Name, publish.Name)
                    .SetProperty(e => e.IsWithdrawn, false)
                    .SetProperty(e => e.TimePublished, now), cancellationToken);
            if (affected != 1) return Refused(PublicationPublishStatusEnum.Stale);
        }

        context.PublicationVersion.Add(new() { PublicationID = id, Number = number, AuthorID = userID, Json = publish.Json, TimePublished = now });

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsConstraint(exception))
        {
            // Two first publishes of one item at once: the other one made it.
            return Refused(PublicationPublishStatusEnum.AlreadyPublished);
        }

        await transaction.CommitAsync(cancellationToken);

        return new(PublicationPublishStatusEnum.Published, new(id, publish.Kind, publish.RootID, publish.Name, publisherName, number, Offset(now), true, false));
    }

    public async Task<PublicationInfo?> Read(Guid userID, Guid id, CancellationToken cancellationToken = default)
    {
        return (await ReadList(userID, [id], cancellationToken)).FirstOrDefault();
    }

    public async Task<PublicationVersion?> ReadVersion(Guid userID, Guid id, int number, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (!await Visible(context, userID).AnyAsync(x => x.ID == id, cancellationToken)) return null;

        TablePublicationVersion? row = await context.PublicationVersion.AsNoTracking().FirstOrDefaultAsync(x => x.PublicationID == id && x.Number == number, cancellationToken);

        return row is null ? null : new(id, row.Number, Offset(row.TimePublished), row.Json);
    }

    public async Task<IReadOnlyList<PublicationInfo>> ReadList(Guid userID, IReadOnlyList<Guid> idList, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var rowList = await Visible(context, userID)
            .Where(x => idList.Contains(x.ID))
            .Join(context.Publisher, x => x.OwnerID, x => x.UserID, (publication, publisher) => new { Publication = publication, publisher.Name })
            .ToListAsync(cancellationToken);

        return [.. rowList.Select(x => InfoOf(x.Publication, x.Name, userID))];
    }

    public async Task<PublicationSearchResult> Search(Guid userID, PublicationSearch search, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        IQueryable<TablePublication> query = Visible(context, userID);
        query = search.IsMine ? query.Where(x => x.OwnerID == userID) : query.Where(x => !x.IsWithdrawn);
        if (search.Kind is { } kind) query = query.Where(x => x.Kind == kind);

        var rowList = await query
            .Join(context.Publisher, x => x.OwnerID, x => x.UserID, (publication, publisher) => new { Publication = publication, publisher.Name })
            .OrderByDescending(x => x.Publication.TimePublished).ThenByDescending(x => x.Publication.ID)
            .ToListAsync(cancellationToken);

        // Matched here, not in the database, which tells upper from lower case only for the letters of English.
        string text = search.Text.Trim();
        List<PublicationInfo> found =
        [
            .. rowList
                .Where(x => x.Publication.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
                .Skip((int)Math.Min((long)search.Page * SearchPageSize, int.MaxValue))
                .Take(SearchPageSize + 1)
                .Select(x => InfoOf(x.Publication, x.Name, userID))
        ];

        return new(found.Take(SearchPageSize).ToList(), found.Count > SearchPageSize);
    }

    public async Task<bool> Unpublish(Guid userID, Guid id, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.Publication.Where(x => x.ID == id && x.OwnerID == userID).ExecuteUpdateAsync(x => x.SetProperty(e => e.IsWithdrawn, true), cancellationToken) == 1;
    }

    // The one rule of who sees what.
    private static IQueryable<TablePublication> Visible(ServerDataContext context, Guid userID)
    {
        return context.Publication.AsNoTracking().Where(x => !x.IsWithdrawn || x.OwnerID == userID);
    }

    private static PublicationInfo InfoOf(TablePublication row, string publisherName, Guid userID)
    {
        return new(row.ID, row.Kind, row.RootID, row.Name, publisherName, row.LatestVersion, Offset(row.TimePublished), row.OwnerID == userID, row.IsWithdrawn);
    }

    private static PublicationPublishResult Refused(PublicationPublishStatusEnum status) => new(status, null);

    private static bool IsConstraint(DbUpdateException exception) => exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintErrorCode };

    private static DateTimeOffset Offset(DateTime time) => new(DateTime.SpecifyKind(time, DateTimeKind.Utc));
}
