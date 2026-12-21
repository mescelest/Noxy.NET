using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface IPlaylistMarkService
{
    // Raised when a mark may have changed: a download, a sync, or what is playing.
    event Action? Changed;

    // The playlist that is playing right now, on this device or on the one this device controls; null when nothing plays. Changed is raised when it changes.
    Guid? PlayingPlaylistID { get; }

    // The mark of each of the playlists, by its ID.
    Task<Dictionary<Guid, PlaylistMarkEnum>> Get(IReadOnlyCollection<ResponsePlaylist> playlistList);
}
