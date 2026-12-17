using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface IArtService
{
    // Raised when an album's picture changed in the metadata sync, so what shows it can ask again.
    event Action? Changed;

    // The version of the album's picture (the album's art time), or null when the album is unknown or has no picture. It asks for no picture and makes no request, so what shows many pictures can ask it for each of them and ask for the picture itself only when it has none of that version.
    Task<DateTime?> GetAlbumArtVersion(Guid albumID);

    // A data:image/jpeg;base64 address for the album's picture at that size, or null when the album has none, it cannot be had now, or it is not held. An album with no art time never causes a request; a picture is downloaded once for each version and size and kept on the device.
    Task<string?> GetAlbumArtUri(Guid albumID, ArtResolutionEnum resolution);

    // The same picture as bytes (a JPEG) at full size, which is what files and the media notification carry, with the same cases for null: no album, no picture, or not available now.
    Task<byte[]?> GetAlbumArt(Guid albumID);

    // A playlist's own picture at that size, in the version the playlist says it has. Cached and null as an album's is.
    Task<string?> GetPlaylistArtUri(Guid playlistID, DateTime version, ArtResolutionEnum resolution);
}
