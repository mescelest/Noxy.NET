namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

// The stored pictures, one for each album or playlist that has one, by its ID: the thumbnail as it is, and next to it the small picture lists and tables use.
public interface IArtStorageService
{
    // Written to a temporary name and moved into place, so a reader never sees half a file. Replaces a picture that is there, and drops its small picture, which was made from the old one.
    Task SaveArt(Guid albumID, byte[] jpeg, CancellationToken cancellationToken = default);

    // The caller owns the stream. Null when the album has no picture.
    Stream? OpenArt(Guid albumID);

    // Written the same way as the picture. Replaces a small picture that is there.
    Task SaveSmallArt(Guid albumID, byte[] jpeg, CancellationToken cancellationToken = default);

    // The caller owns the stream. Null when there is no small picture yet (made the first time it is asked for).
    Stream? OpenSmallArt(Guid albumID);

    // Safe to repeat: a picture that is already gone is left alone. Takes the small picture with it.
    void DeleteArt(Guid albumID);
}
