using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

// An account can have several live sessions. A device is in at most one; every call that names a device works on the session that device is in.
public interface ILiveSessionService
{
    // The reconnect rule: refused only while another online device of the session is active and playing. On acceptance the claimant is the active device and its queue replaces the session's. A device that is in no session starts one.
    Task<bool> Claim(Guid userID, Guid deviceID, RequestClaimActive request);

    // A state report: accepted only from the active device and only with a higher revision than the last one.
    Task<bool> Report(Guid userID, Guid deviceID, RequestReportPlayerState state);

    // Applies a queue edit from any device of the session (the active-device-only kinds from the active device alone). Null when the device has no session or the edit changed nothing.
    Task<ResponseQueueDelta?> Edit(Guid userID, Guid deviceID, QueueEdit edit, CancellationToken cancellationToken = default);

    ResponseQueue? GetQueue(Guid userID, Guid deviceID);

    ResponsePlayerState? GetState(Guid userID, Guid deviceID);

    // The active device of the session the device is in.
    Guid? GetActiveDeviceID(Guid userID, Guid deviceID);

    Guid? GetSessionID(Guid userID, Guid deviceID);

    // Every session of the account that has a device online in it.
    List<ResponseSession> GetSessionList(Guid userID);

    // Puts the device in the session, after taking it out of the one it was in. False when the session is gone or is not the user's.
    Task<bool> Join(Guid userID, Guid deviceID, Guid sessionID);

    // Takes the device out of its session. A leaving active device stops being the active one; the last device to leave ends the session.
    Task Leave(Guid userID, Guid deviceID);

    // Puts a device that dropped out of a session less than the grace period ago back in it. Returns the session, or null.
    Task<Guid?> Rejoin(Guid userID, Guid deviceID);

    // For a device that registers while it is the active one: nothing says it still plays (its app may have restarted), so the session is paused with nobody active. One that does still play claims right after.
    Task ReleaseActive(Guid userID, Guid deviceID);

    // Moves playback inside the caller's session to another online member. Returns false when it is refused (no session, no active device, the target is offline, not in the session or already active, or another transfer is pending); true once it is under way.
    // The active device is asked for a final state, then the target is started with it and the queue, and the target must claim. A failure is pushed as a transfer failed notification and the old device stays active.
    Task<bool> Transfer(Guid userID, Guid callerDeviceID, Guid targetDeviceID, Func<Guid, Task> requestFinalState, Func<Guid, ResponsePlayerState, ResponseQueue, Task> startTarget);

    // A command was sent: the idle countdown of the device's session starts over.
    void Touch(Guid userID, Guid deviceID);

    // Tells every device of the account the sessions again, after something they show changed (a device name).
    Task AnnounceSessionList(Guid userID);
}
