using Fluxor;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Features.Player;
using Noxy.NET.MediaPlayer.Presentation.Features.Session;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// What the phone's players show: this device's own player, or the active device's when this device controls another one. The same figures reach the mini player, the full player and the system controls.
public class PlaybackDisplayReader(
    IState<FeaturePlayerState> statePlayer,
    IState<FeatureLibraryState> stateLibrary,
    IState<FeatureSessionState> stateSession,
    IPlayerService servicePlayer,
    IRemotePlaybackService serviceRemote,
    IQueueService serviceQueue)
{
    // A controller works the position out from the active device's last report; this device reads its own player as it is now.
    public TimeSpan Position => IsController ? serviceRemote.GetPosition() : servicePlayer.Position;

    public bool IsController => serviceRemote.Role == PlaybackRoleEnum.Controller;

    // The display as it is now. A thumb that is being dragged gives its own position.
    public PlaybackDisplay Read(TimeSpan? dragPosition = null)
    {
        ResponsePlayerState? remote = IsController ? serviceRemote.Remote?.State : null;
        string? activeName = serviceRemote.DeviceList.FirstOrDefault(x => x.DeviceID == serviceRemote.ActiveDeviceID)?.Name;

        return PlaybackDisplay.Of(statePlayer.Value.Snapshot, remote, dragPosition ?? Position, MediaOf, serviceQueue.MediaFileIDOfItem, activeName, stateSession.Value.IsOffline);
    }

    private ResponseMediaFile? MediaOf(Guid id)
    {
        return stateLibrary.Value.MediaList.Find(x => x.ID == id);
    }
}
