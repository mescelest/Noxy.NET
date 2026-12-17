using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Metadata;
using Noxy.NET.MediaPlayer.Application.Queries.Playlist;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Playlist;

public class HandlerPlaylistArt(IUnitOfWorkFactory factoryUnitOfWork, IETagService serviceETag, IArtStorageService serviceArtStorage, ISmallArtService serviceSmallArt) : IQueryHandler<QueryPlaylistArt, ArtPicture?>
{
    // Added to the stamps of the small picture, so its tag is never the full picture's.
    private static readonly (Guid ID, DateTime TimeModified) SmallStamp = (Guid.Empty, DateTime.UnixEpoch);

    public async ValueTask<ArtPicture?> Handle(QueryPlaylistArt query, CancellationToken cancellationToken)
    {
        EntityPlaylist? playlist;
        await using (IUnitOfWork uow = factoryUnitOfWork.Create())
        {
            playlist = await uow.Playlist.FindPlaylist(query.PlaylistID, query.UserID, cancellationToken);
        }

        if (playlist?.TimeArtModified is not { } timeArtModified) return null;

        List<(Guid ID, DateTime TimeModified)> stampList = [(playlist.ID, timeArtModified)];
        if (query.Resolution == ArtResolutionEnum.Small) stampList.Add(SmallStamp);

        string eTag = serviceETag.Compute(stampList);
        if (!string.IsNullOrWhiteSpace(query.IfNoneMatch) && serviceETag.Matches(query.IfNoneMatch, eTag)) return new(eTag, null);

        if (query.Resolution == ArtResolutionEnum.Small)
        {
            byte[]? small = await serviceSmallArt.GetSmall(playlist.ID, cancellationToken);
            return small is null ? null : new(eTag, small);
        }

        await using Stream? stream = serviceArtStorage.OpenArt(playlist.ID);
        if (stream is null) return null;

        using MemoryStream copy = new();
        await stream.CopyToAsync(copy, cancellationToken);
        return new(eTag, copy.ToArray());
    }
}
