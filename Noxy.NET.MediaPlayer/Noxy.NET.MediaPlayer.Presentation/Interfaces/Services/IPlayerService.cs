using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Plays the current item of the queue (IQueueService) from the file store only: a media file that is on the device is played with no network call, one that is missing is downloaded first. The same media file can be in the queue twice.
public interface IPlayerService
{
    // Raised when the queue, the current item, the play state or the position changed.
    event Action? Changed;

    // The queue's current item; null when nothing is loaded.
    QueueItem? Current { get; }

    LiveQueue Queue { get; }

    // Whether the device reports playing. Right after a play it is false for a moment while the file opens, so it cannot tell a start that is on its way from one that did not happen: see IsLoaded.
    bool IsPlaying { get; }

    // Whether a media file is loaded and has not been let go of: it was started or resumed, or loaded paused. True while the device is still opening it.
    bool IsLoaded { get; }

    // No current item: the player has nothing to play.
    bool IsDisabled { get; }

    TimeSpan Position { get; }

    TimeSpan Duration { get; }

    double Volume { get; }

    // True while the current item is being downloaded before it can play.
    bool IsWaiting { get; }

    // The modes that apply to the queue: the playing playlist's own when it has one, else the user's setting.
    ShuffleModeEnum Shuffle { get; }

    RepeatModeEnum Repeat { get; }

    // The playlist the queue plays, null for the Library or an empty queue.
    Guid? PlaylistID { get; }

    // Set by Seek so that a seek counts as a change to report; the reporter clears it.
    bool PositionJumped { get; set; }

    // What the file of an item is like, or Failed when it could not be played.
    FileSyncStateEnum StateOf(QueueItem item);

    // Builds the queue from the Library (the search and sort as the screen shows them) in the effective shuffle mode, starting at that media file, and plays it.
    Task StartLibrary(Guid mediaFileID, LibrarySortEnum sort, bool descending, string search);

    // The same for the songs of an artist, an album or a genre (kind says which, metadataID is its ID), searched and sorted as the page shows them (an album plays in its own order). Throws ArgumentOutOfRangeException for any other kind.
    Task StartMetadata(QueueSourceKindEnum kind, Guid metadataID, Guid mediaFileID, LibrarySortEnum sort, bool descending, string search);

    // The same for a playlist, from the entry (the first one when null). Reports the playlist as played once it starts; offline that is ignored.
    Task StartPlaylist(Guid playlistID, Guid? startEntryID = null);

    // Plays the queue's current item from the start (Continue, a transfer, a jump). Does nothing without one. A temporary song is dropped first.
    Task PlayCurrent();

    // Whether a song is playing outside the queue (see PlayTemporary).
    bool IsTemporary { get; }

    // The media file of the temporary song; null when there is none.
    Guid? TemporaryMediaFileID { get; }

    // Plays the media file as the current item without touching the queue or its history: the first call remembers the current item, its position and that it was not asked to play, and later calls only swap the song. While it lasts Current is that song, Next, Previous and the end of the song leave the queue alone, and nothing is opened ahead. Local to this device.
    Task PlayTemporary(Guid mediaFileID);

    // Stops the temporary song and loads the queue's current item again, paused, at the position it was at (the item that is current now, from its start, when the queue moved on). With no current item the player is left empty. Does nothing without a temporary song.
    Task EndTemporary();

    Task Pause();

    // Stops and lets go of the loaded file. The queue stays.
    Task Unload();

    // Does nothing when nothing is loaded. True when a loaded media file was resumed; the player may not report playing yet, so IsPlaying cannot tell.
    Task<bool> Resume();

    Task Seek(TimeSpan position);

    // Jumps to an item of the queue and plays it: one ahead (the user queue or the source part) is advanced to, one behind (history) is stepped back to. The items skipped on the way are dropped, or kept in history when keepSkipped is set. An item that is not in the queue does nothing.
    Task JumpTo(Guid itemID, bool keepSkipped);

    // The next playable item: the user queue first, then the source part. At the end the repeat mode decides; with no repeat nothing happens.
    Task Next();

    // Past 3 seconds, or while the current media file is deleted, the current item starts again; otherwise the last played item plays.
    Task Previous();

    // Reads the volume stored on this device, once, so Volume is right before anything has played. Does nothing after the user set a volume on this device.
    Task LoadVolume();

    // Clamped to 0 to 1. Applied at once and kept on the device.
    Task SetVolume(double volume);

    // Clamped to 0 to 1. Applied at once but not saved: for each step of a drag, with SetVolume called once at the end.
    Task PreviewVolume(double volume);

    // Writes the playing playlist's own mode (the global setting for the Library) and builds the source part again from the current item. Throws when the server cannot be reached or refuses; the mode is unchanged then.
    Task SetShuffle(ShuffleModeEnum shuffle);

    Task SetRepeat(RepeatModeEnum repeat);

    // Stops, releases the file and empties the queue and its local copy.
    Task Clear();

    // Run for a media file that is on the device, after it was downloaded if it had to be and before it is loaded to play, while the player holds the file. The start waits for it and goes on whatever it does: an exception is logged and does not stop the song. Not run again when a file is loaded back after a tag write.
    Func<Guid, Task>? PrepareFile { get; set; }

    // Lets go of a media file for a tag write: when it is the current item, loaded and not playing, it is unloaded and the position it was at is returned. Null when it is not (a file that plays is never let go of).
    Task<TimeSpan?> ReleaseForWrite(Guid mediaFileID);

    // Loads the media file again, paused, at the position ReleaseForWrite returned. Does nothing when the player moved on in the meantime (another item, a new play).
    Task ReloadAfterWrite(Guid mediaFileID, TimeSpan position);
}
