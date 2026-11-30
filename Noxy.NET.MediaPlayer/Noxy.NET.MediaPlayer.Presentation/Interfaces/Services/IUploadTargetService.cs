namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Where files that are dropped or picked go. They always go into the library; with a playlist open they are also added to it. A page says which playlist it shows while it is open.
public interface IUploadTargetService
{
    // Raised when PlaylistID changes.
    event Action? Changed;

    // The playlist that is open and takes the uploads too; null when none is.
    Guid? PlaylistID { get; }

    void SetPlaylist(Guid playlistID);

    // Does nothing unless that playlist is the one set: a page that is left after the next one has set its own must not take that one away.
    void ClearPlaylist(Guid playlistID);
}
