using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Metadata;
using Noxy.NET.MediaPlayer.Application.Queries.Metadata;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Metadata.Album;

public class HandlerAlbumArt(IUnitOfWorkFactory factoryUnitOfWork, IETagService serviceETag, IArtStorageService serviceArtStorage, ISmallArtService serviceSmallArt) : IQueryHandler<QueryAlbumArt, ArtPicture?>
{
    // Added to the stamps of the small picture, so its tag is never the full picture's.
    private static readonly (Guid ID, DateTime TimeModified) SmallStamp = (Guid.Empty, DateTime.UnixEpoch);

    public async ValueTask<ArtPicture?> Handle(QueryAlbumArt query, CancellationToken cancellationToken)
    {
        EntityAlbum? album;
        await using (IUnitOfWork uow = factoryUnitOfWork.Create())
        {
            album = await uow.Metadata.FindAlbum(query.AlbumID, query.UserID, cancellationToken);
        }

        if (album?.TimeArtModified is not { } timeArtModified) return null;

        // The picture only ever changes with its time, so the time (and which size) is the whole stamp.
        List<(Guid ID, DateTime TimeModified)> stampList = [(album.ID, timeArtModified)];
        if (query.Resolution == ArtResolutionEnum.Small) stampList.Add(SmallStamp);

        string eTag = serviceETag.Compute(stampList);
        if (!string.IsNullOrWhiteSpace(query.IfNoneMatch) && serviceETag.Matches(query.IfNoneMatch, eTag)) return new(eTag, null);

        if (query.Resolution == ArtResolutionEnum.Small)
        {
            byte[]? small = await serviceSmallArt.GetSmall(album.ID, cancellationToken);
            return small is null ? null : new(eTag, small);
        }

        await using Stream? stream = serviceArtStorage.OpenArt(album.ID);
        if (stream is null) return null;

        using MemoryStream copy = new();
        await stream.CopyToAsync(copy, cancellationToken);
        return new(eTag, copy.ToArray());
    }
}
