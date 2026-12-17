using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

// The pictures this device keeps, at most one for each album or playlist and size, each with the version (the art time) it was downloaded for.
public interface IArtCacheStore
{
    // Null when there is no copy for that version and size: none at all, or one of another version.
    Task<byte[]?> Get(Guid albumID, DateTime version, ArtResolutionEnum resolution);

    // Replaces any copy of the album at that size, whatever its version. The copy at the other size stays.
    Task Save(Guid albumID, DateTime version, ArtResolutionEnum resolution, byte[] bytes);

    // Every size of the album. An album with no copy is harmless.
    Task Delete(Guid albumID);

    // Every copy: the pictures belong to the account that was signed in, so a wipe of the local data takes them too.
    Task Clear();
}
