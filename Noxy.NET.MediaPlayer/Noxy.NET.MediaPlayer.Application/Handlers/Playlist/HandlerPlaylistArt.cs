using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Metadata;
using Noxy.NET.MediaPlayer.Application.Queries.Playlist;
using Noxy.NET.MediaPlayer.Domain.Entities;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Playlist;

public class HandlerPlaylistArt(IUnitOfWorkFactory factoryUnitOfWork, IETagService serviceETag, IArtStorageService serviceArtStorage) : IQueryHandler<QueryPlaylistArt, ArtPicture?>
{
    public async ValueTask<ArtPicture?> Handle(QueryPlaylistArt query, CancellationToken cancellationToken)
    {
        EntityPlaylist? playlist;
        await using (IUnitOfWork uow = factoryUnitOfWork.Create())
        {
            playlist = await uow.Playlist.FindPlaylist(query.PlaylistID, query.UserID, cancellationToken);
        }

        if (playlist?.TimeArtModified is not { } timeArtModified) return null;

        string eTag = serviceETag.Compute([(playlist.ID, timeArtModified)]);
        if (!string.IsNullOrWhiteSpace(query.IfNoneMatch) && serviceETag.Matches(query.IfNoneMatch, eTag)) return new(eTag, null);

        await using Stream? stream = serviceArtStorage.OpenArt(playlist.ID);
        if (stream is null) return null;

        using MemoryStream copy = new();
        await stream.CopyToAsync(copy, cancellationToken);
        return new(eTag, copy.ToArray());
    }
}
