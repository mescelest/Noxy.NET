using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// What every screen calls to play. A device that is a controller sends each action to the active device (a queue edit to the server) and changes nothing here until the pushed result arrives; a device that is the active one, or plays alone, does it on its own player and queue. When nobody is active the action runs here.
public interface IPlaybackControlService
{
    // A transfer this device asked for did not work.
    event Action? TransferFailed;

    // True when there is a queue to go on with: it has a current item and nothing plays (for a controller, the active device by its last report).
    bool CanContinue { get; }

    Task Play();

    Task Pause();

    // Pauses when the player that matters plays (the active device's reported state for a controller, otherwise this device's player); otherwise plays, and continues the saved queue when there is one to continue.
    Task TogglePlay();

    // A controller sends one command after the changes of a drag have stopped for PresentationConstants.RemoteDeferMilliseconds; the local player changes at once on a device that is not a controller.
    Task Seek(TimeSpan position);

    Task Next();

    Task Previous();

    // 0 to 100. Deferred like Seek on a controller.
    Task SetVolume(int volume);

    // 0 to 100, for each step of a drag. This device changes its sound at once without saving it; a controller sends the last step after a pause, like SetVolume.
    Task PreviewVolume(int volume);

    Task SetShuffle(ShuffleModeEnum shuffle);

    Task SetRepeat(RepeatModeEnum repeat);

    // With nothing to play, the song becomes the current one of a new queue, without playing.
    Task PlayNext(Guid mediaFileID);

    Task AddToQueue(Guid mediaFileID);

    Task RemoveFromQueue(Guid itemID);

    // The item takes its place after the anchor; no anchor puts it at the front of the user queue.
    Task MoveInQueue(Guid itemID, Guid? afterItemID);

    // A click in the queue panel.
    Task JumpTo(Guid itemID, bool keepSkipped);

    Task StartLibrary(Guid mediaFileID, LibrarySortEnum sort, bool descending, string search);

    // An artist, an album or a genre (kind says which), from that media file. Anything else than those three kinds throws ArgumentOutOfRangeException.
    Task StartMetadata(QueueSourceKindEnum kind, Guid metadataID, Guid mediaFileID, LibrarySortEnum sort, bool descending, string search);

    Task StartPlaylist(Guid playlistID, Guid? entryID = null);

    // Moves playback to a device of the account (a controller may name itself: "play here"). Throws InvalidOperationException, with the reason, when offline, with no live session, or when the server does not start it. Moving to the device that already plays does nothing.
    Task Transfer(Guid deviceID);

    // Resumes the saved queue at its saved position (a controller tells the active device to play). False, with nothing done, when there is nothing to resume.
    Task<bool> Continue();

    // Puts this device in another session. A device that makes the sound stops first, so nothing plays from the queue it leaves. False when the session could not be joined.
    Task<bool> JoinSession(Guid sessionID);

    // Takes this device out of its session. A device that makes the sound stops first.
    Task LeaveSession();
}
