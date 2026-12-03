using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface ISongSaveService
{
    // Writes what differs: the plain fields, then the artists, the album and the genres, each as a call of its own. A part that fails (a refusal or a lost connection) is reported and does not stop the others; there is no transaction across them. Anything else thrown goes on.
    Task<SongSaveResult> Save(SongEdit edit);
}
