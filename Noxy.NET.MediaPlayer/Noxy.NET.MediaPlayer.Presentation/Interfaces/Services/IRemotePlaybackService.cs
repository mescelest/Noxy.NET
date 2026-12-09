using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// What this device knows of the live session: the devices, the active device's state, and this device's role. It keeps the local copy of the queue in step with the server's deltas and snapshots.
public interface IRemotePlaybackService
{
    // Raised when the role, the devices or the remote state changed.
    event Action? Changed;

    // Raised each time this device finished registering with the server (after the connection was made), once the device list and the live session are known.
    event Action? Registered;

    // A transfer this device asked for did not work.
    event Action? TransferFailed;

    // The device came online while sessions were running and its join mode says to ask: the sessions it can join. Raised once per connection.
    event Action<List<ResponseSession>>? JoinPromptRequested;

    // Derived, never stored: Local when not connected or nobody is active, Active when this device is, Controller when another one is.
    PlaybackRoleEnum Role { get; }

    // The devices of the session this device is in (the one that is active is marked); empty when it is in no session.
    List<ResponseDevice> DeviceList { get; }

    // Every session of the account that has a device online in it, this device's own included.
    List<ResponseSession> SessionList { get; }

    // The session this device is in; null when it plays alone and has not started one.
    Guid? OwnSessionID { get; }

    // The active device's last reported state; null when there is none.
    RemoteState? Remote { get; }

    Guid? ActiveDeviceID { get; }

    bool IsOnline { get; }

    // A live session exists on the server (also when its active device dropped).
    bool HasSession { get; }

    // The reported position plus the time since it arrived while playing; never goes backwards between reports.
    TimeSpan GetPosition();

    // Where the session was when this device last stopped seeing it (it left, the session ended, the connection dropped).
    TimeSpan LeftPosition { get; }

    // Sends this device's ID and name and stores the session list. Done by itself on every connection; a device that is in no session then follows its join mode.
    Task Register();

    // Sends the stored name of this device, for the other devices to show. Offline it does nothing: registering sends the name.
    Task Rename();

    // The reporter calls this when the server accepted this device's claim, so the role is Active before the server's push arrives.
    void MarkActive();

    // Puts this device in the session. False when it could not be joined (it ended, or this device is offline).
    Task<bool> Join(Guid sessionID);

    // Takes this device out of its session; it is alone again at once.
    Task Leave();
}
