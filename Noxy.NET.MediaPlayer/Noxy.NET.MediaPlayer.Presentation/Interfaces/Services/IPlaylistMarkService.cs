using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface IPlaylistMarkService
{
    // Raised when a mark may have changed: a download, a sync, or what is playing.
    event Action? Changed;

    // The mark of each of the playlists, by its ID.
    Task<Dictionary<Guid, PlaylistMarkEnum>> Get(IReadOnlyCollection<ResponsePlaylist> playlistList);
}
