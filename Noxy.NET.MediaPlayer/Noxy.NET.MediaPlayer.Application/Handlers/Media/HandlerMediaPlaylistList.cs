using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Media;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Extensions;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Media;

public class HandlerMediaPlaylistList(IUnitOfWorkFactory factoryUnitOfWork) : IQueryHandler<QueryMediaPlaylistList, List<ResponsePlaylist>>
{
    // The playlists of the user that hold the song, with their whole entry count. Throws MediaNotFoundException for an unknown song or another user's song.
    public async ValueTask<List<ResponsePlaylist>> Handle(QueryMediaPlaylistList query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        _ = await uow.Media.FindMediaFile(query.ID, query.UserID, cancellationToken) ?? throw new MediaNotFoundException();

        List<EntityPlaylist> playlistList = await uow.Playlist.GetPlaylistListByMediaFileID(query.UserID, query.ID, cancellationToken);

        List<ResponsePlaylist> responseList = [];
        foreach (EntityPlaylist playlist in playlistList)
        {
            responseList.Add(playlist.ToResponse(playlist.EntryList.Count, await uow.Playlist.GetDuration([.. playlist.EntryList.Select(x => x.MediaFileID)], cancellationToken)));
        }

        return responseList;
    }
}
