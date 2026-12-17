namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// The pictures of IArtService as short addresses: a picture goes to the page once for each version, and every place that shows it gets the same short address, so a render never carries the picture itself.
public interface IArtBlobService : IAsyncDisposable
{
    // A short address for the album's picture, or null when the album has none, it cannot be had now, or the page cannot keep it.
    Task<string?> GetAlbumUri(Guid albumID);

    // The same for a playlist's own picture, in the version the playlist says it has.
    Task<string?> GetPlaylistUri(Guid playlistID, DateTime version);
}
