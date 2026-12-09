using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Playlist;
using Noxy.NET.MediaPlayer.Application.Queries.Playlist;
using Noxy.NET.MediaPlayer.Domain.Extensions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Playlist;

public class HandlerPlaylistList(IUnitOfWorkFactory factoryUnitOfWork, IETagService serviceETag) : IQueryHandler<QueryPlaylistList, PlaylistLibrary>
{
    // A chosen hue is 0 to 359, so a playlist that has none stamps as one below it.
    private const int NoArtHue = -1;

    public async ValueTask<PlaylistLibrary> Handle(QueryPlaylistList query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        if (!string.IsNullOrWhiteSpace(query.IfNoneMatch))
        {
            List<PlaylistStamp> stampList = await uow.Playlist.GetPlaylistStampList(query.UserID, cancellationToken);
            string current = serviceETag.ComputeCounted(stampList.SelectMany(x => ETagStamps(x.ID, x.TimeModified, x.TimeLastPlayed, x.Position, x.ArtHue, x.Duration)));
            if (serviceETag.Matches(query.IfNoneMatch, current)) return new(current, null);
        }

        // The ETag comes from the list that is returned, so the two can never disagree.
        List<PlaylistSummary> summaryList = await uow.Playlist.GetPlaylistSummaryList(query.UserID, cancellationToken);
        return new(serviceETag.ComputeCounted(summaryList.SelectMany(x => ETagStamps(x.Playlist.ID, x.Playlist.TimeModified, x.Playlist.TimeLastPlayed, x.Playlist.Position, x.Playlist.ArtHue, x.Duration))),
            [.. summaryList.Select(x => x.Playlist.ToResponse(x.EntryCount, x.Duration))]);
    }

    // A play moves the list ETag, so a device refetches the list for the new stamp, but it is not part of the detail ETag. So does a new position, carried as the count of the stamp.
    private static List<(Guid ID, DateTime TimeModified, int Count)> ETagStamps(Guid id, DateTime timeModified, DateTime? timeLastPlayed, int position, int? artHue, TimeSpan duration)
    {
        return [(id, timeModified, position), (id, timeLastPlayed ?? DateTime.MinValue, position), (id, DateTime.MinValue, artHue ?? NoArtHue), (id, new(duration.Ticks), position)];
    }
}
