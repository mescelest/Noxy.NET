using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Playlist;
using Noxy.NET.MediaPlayer.Application.Extensions;
using Noxy.NET.MediaPlayer.Application.Handlers.Abstractions;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Extensions;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Playlist;

public class HandlerPlaylistArtSet(IUnitOfWorkFactory factoryUnitOfWork, IPublisher publisher, TimeProvider time, IThumbnailService serviceThumbnail, IArtStorageService serviceArtStorage)
    : BaseHandlerPlaylistChange<CommandPlaylistArtSet, ResponsePlaylist>(factoryUnitOfWork, publisher, time)
{
    private readonly TimeProvider _time = time;

    public override async ValueTask<ResponsePlaylist> Handle(CommandPlaylistArtSet command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = FactoryUnitOfWork.Create();

        EntityPlaylist playlist = await uow.LoadPlaylistWithEntries(command.UserID, command.ID, cancellationToken);
        TimeSpan duration = await uow.Playlist.GetDuration([.. playlist.EntryList.Select(x => x.MediaFileID)], cancellationToken);

        if (command.Picture is { } picture)
        {
            byte[] thumbnail = serviceThumbnail.CreateThumbnail(picture) ?? throw new InvalidMetadataOperationException("The picture is not an image that can be used.");
            await serviceArtStorage.SaveArt(playlist.ID, thumbnail, cancellationToken);
            playlist.TimeArtModified = _time.GetUtcNow().UtcDateTime;
            await Save(uow, command.UserID, playlist, cancellationToken);
        }
        else if (playlist.TimeArtModified is not null)
        {
            playlist.TimeArtModified = null;
            await Save(uow, command.UserID, playlist, cancellationToken);
            serviceArtStorage.DeleteArt(playlist.ID);
        }

        return playlist.ToResponse(playlist.EntryList.Count, duration);
    }
}
