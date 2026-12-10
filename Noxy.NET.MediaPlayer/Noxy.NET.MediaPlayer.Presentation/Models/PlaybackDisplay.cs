using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the player bar shows. A controller shows what the active device reports; any other device shows its own player.
public sealed record PlaybackDisplay(
    bool IsController,
    bool IsPlaying,
    TimeSpan Position,
    TimeSpan Duration,
    int VolumePercent,
    ShuffleModeEnum Shuffle,
    RepeatModeEnum Repeat,
    string Title,
    string Artist,
    string Status,
    Guid? AlbumID = null,
    bool IsWaiting = false,
    Guid? MediaFileID = null)
{
    // remote is the active device's state when this device is a controller, otherwise null; it names the queue item that plays there, so mediaFileIDOfItem tells which song that is. position is read by the caller, since it differs between the two and moves on every tick.
    public static PlaybackDisplay Of(PlayerSnapshot snapshot, ResponsePlayerState? remote, TimeSpan position, Func<Guid, ResponseMediaFile?> mediaOf, Func<Guid, Guid?> mediaFileIDOfItem, string? activeDeviceName, bool isOffline)
    {
        if (remote is not null)
        {
            ResponseMediaFile? remoteMedia = remote.CurrentItemID is { } itemID && mediaFileIDOfItem(itemID) is { } mediaFileID ? mediaOf(mediaFileID) : null;
            string status = string.Format(PresentationTexts.PlayerStatusPlayingOn, activeDeviceName ?? PresentationTexts.PlayerStatusAnotherDevice);

            return new(true, remote.IsPlaying, position, remoteMedia?.Duration ?? TimeSpan.Zero, remote.Volume, remote.Shuffle, remote.Repeat, remote.Title ?? string.Empty, remote.Artist ?? string.Empty, status, remoteMedia?.AlbumID,
                MediaFileID: remoteMedia?.ID);
        }

        ResponseMediaFile? media = snapshot.Current is { } current ? mediaOf(current.MediaFileID) : null;

        return new(false, snapshot.IsPlaying, position, snapshot.Duration, (int)Math.Round(snapshot.Volume * 100), snapshot.Shuffle, snapshot.Repeat, media?.Title ?? string.Empty, media?.Artist ?? string.Empty, LocalStatus(isOffline),
            media?.AlbumID, snapshot.IsWaiting, media?.ID);
    }

    // A wait for a download has no words: the player bar shows it on the album picture (IsWaiting).
    private static string LocalStatus(bool isOffline) => isOffline ? PresentationTexts.PlayerStatusOffline : string.Empty;
}
