using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class RemotePlaybackService : IRemotePlaybackService
{
    private readonly Lock _lock = new();
    private readonly IMediaHubService _serviceMediaHub;
    private readonly IDeviceService _serviceDevice;
    private readonly IQueueService _serviceQueue;
    private readonly ISettingService _serviceSetting;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RemotePlaybackService> _logger;

    // The queue's work (deltas, snapshots, registering) runs one step at a time in the order it arrived: a delta applied before the one ahead of it would look like a gap.
    private Task _tail = Task.CompletedTask;
    private List<ResponseSession> _sessionList = [];
    private Guid? _ownSessionID;
    private RemoteState? _remote;
    private Guid? _activeDeviceID;
    private Guid? _deviceID;
    private bool _hasSession;

    // Whether this connection has already settled what to do about the sessions that were running: it asks once, not on every list that follows.
    private bool _joinDecided;

    // While registering, the server pushes the queue and the state of a session that is already live before it answers. The queue is held back until the answer says whether somebody is active.
    private bool _registering;
    private ResponseQueue? _pendingSnapshot;

    // The highest position shown for the current report window, so that a late report does not make the position jump back.
    private double _floorSeconds;

    public RemotePlaybackService(IMediaHubService serviceMediaHub, IDeviceService serviceDevice, IQueueService serviceQueue, ISettingService serviceSetting, TimeProvider timeProvider, ILogger<RemotePlaybackService> logger)
    {
        _serviceMediaHub = serviceMediaHub;
        _serviceDevice = serviceDevice;
        _serviceQueue = serviceQueue;
        _serviceSetting = serviceSetting;
        _timeProvider = timeProvider;
        _logger = logger;

        serviceMediaHub.Connected += () =>
        {
            lock (_lock) _joinDecided = false;

            Enqueue(Register);
        };
        serviceMediaHub.Disconnected += OnDisconnected;
        serviceMediaHub.SessionListChanged += OnSessionListChanged;
        serviceMediaHub.PlayerStateChanged += OnPlayerStateChanged;
        serviceMediaHub.QueueChanged += delta => Enqueue(() => serviceQueue.ApplyDelta(delta));
        serviceMediaHub.QueueSnapshot += OnQueueSnapshot;
        serviceMediaHub.SessionEnded += OnSessionEnded;
        serviceMediaHub.TransferFailed += () => TransferFailed?.Invoke();
        serviceQueue.GapDetected += () => Enqueue(RequestSnapshot);
    }

    public event Action? Changed;

    public event Action? Registered;

    public event Action? TransferFailed;

    public event Action<List<ResponseSession>>? JoinPromptRequested;

    public PlaybackRoleEnum Role
    {
        get
        {
            lock (_lock)
            {
                if (!IsOnline || _activeDeviceID is null) return PlaybackRoleEnum.Local;

                return _activeDeviceID == _deviceID ? PlaybackRoleEnum.Active : PlaybackRoleEnum.Controller;
            }
        }
    }

    // The devices of the session this device is in; none when it is in no session.
    public List<ResponseDevice> DeviceList
    {
        get
        {
            lock (_lock) return OwnSession()?.MemberList is { } memberList ? [.. memberList] : [];
        }
    }

    public List<ResponseSession> SessionList
    {
        get
        {
            lock (_lock) return [.. _sessionList];
        }
    }

    public Guid? OwnSessionID
    {
        get
        {
            lock (_lock) return _ownSessionID;
        }
    }

    public RemoteState? Remote
    {
        get
        {
            lock (_lock) return _remote;
        }
    }

    public Guid? ActiveDeviceID
    {
        get
        {
            lock (_lock) return _activeDeviceID;
        }
    }

    public bool IsOnline => _serviceMediaHub.IsConnected;

    public bool HasSession
    {
        get
        {
            lock (_lock) return _hasSession;
        }
    }

    public TimeSpan LeftPosition { get; private set; }

    public TimeSpan GetPosition()
    {
        lock (_lock)
        {
            if (_remote is null) return TimeSpan.Zero;

            double seconds = _remote.State.PositionSeconds;
            if (_remote.State.IsPlaying) seconds += Math.Max(0, (Now() - _remote.ReceivedAt).TotalSeconds);

            _floorSeconds = Math.Max(seconds, _floorSeconds);

            return TimeSpan.FromSeconds(_floorSeconds);
        }
    }

    // Called under the lock. Where the session was is kept: this device carries on from there.
    private void ForgetRemote()
    {
        if (_remote is null) return;

        LeftPosition = GetPosition();
        _remote = null;
    }

    public async Task Register()
    {
        Guid deviceID = await _serviceDevice.GetDeviceID();
        string name = await _serviceDevice.GetName();
        lock (_lock)
        {
            _deviceID = deviceID;
            _registering = true;
            _pendingSnapshot = null;
        }

        List<ResponseSession>? sessionList = null;
        ResponseQueue? pending;
        try
        {
            sessionList = await _serviceMediaHub.Invoke<List<ResponseSession>>(MediaHubMethodEnum.RegisterDevice, new RequestRegisterDevice { DeviceID = deviceID, Name = name });
        }
        finally
        {
            lock (_lock)
            {
                _registering = false;
                pending = _pendingSnapshot;
                _pendingSnapshot = null;
                if (sessionList is not null) SetSessionList(sessionList);
            }
        }

        // The queue of a session this device was in and still is: it takes it when another device plays. With nobody active the device keeps its own copy, which is what "Play here" resumes. When it is the active one by now, it claimed while registering, and what was pushed before that is older than its own queue.
        if (pending is not null && Role == PlaybackRoleEnum.Controller) await ApplySnapshot(pending);

        Changed?.Invoke();
        if (sessionList is null) return;

        Registered?.Invoke();
        await DecideJoin();
    }

    // A device that is in no session settles what to do about the running ones by the account's join mode, once per connection.
    private async Task DecideJoin()
    {
        List<ResponseSession> candidateList;
        lock (_lock)
        {
            if (_ownSessionID is not null || _joinDecided || _deviceID is not { } deviceID) return;

            _joinDecided = true;
            candidateList = SessionJoinChoice.CandidateList(_sessionList, deviceID);
        }

        SessionJoinModeEnum mode = await _serviceSetting.GetSessionJoinMode();
        switch (SessionJoinChoice.Decide(mode, candidateList.Count))
        {
            case SessionJoinDecisionEnum.Stay:
                break;
            case SessionJoinDecisionEnum.JoinOne:
                await Join(candidateList[0].SessionID);
                break;
            case SessionJoinDecisionEnum.Prompt:
                JoinPromptRequested?.Invoke(candidateList);
                break;
            default:
                throw new InvalidEnumArgumentException(nameof(mode), (int)mode, typeof(SessionJoinModeEnum));
        }
    }

    public async Task Rename()
    {
        if (!_serviceMediaHub.IsConnected) return;

        string name = await _serviceDevice.GetName();
        try
        {
            await _serviceMediaHub.Send(MediaHubMethodEnum.RenameDevice, name);
        }
        catch (Exception exception)
        {
            // The name is kept and the next registration sends it, so a refusal or a dead connection is not the user's to hear of.
            _logger.LogWarning(exception, "The new device name could not be sent.");
        }
    }

    public async Task<bool> Join(Guid sessionID)
    {
        return await _serviceMediaHub.Invoke<bool>(MediaHubMethodEnum.JoinSession, sessionID);
    }

    public async Task Leave()
    {
        await _serviceMediaHub.Send(MediaHubMethodEnum.LeaveSession, null);

        // The server's list follows; this device is out of the session now, so it does not wait for it.
        lock (_lock)
        {
            _ownSessionID = null;
            ForgetRemote();
            _activeDeviceID = null;
            _hasSession = false;
            _floorSeconds = 0;
        }

        Changed?.Invoke();
    }

    public void MarkActive()
    {
        lock (_lock)
        {
            _activeDeviceID = _deviceID;
            _hasSession = true;
        }

        Changed?.Invoke();
    }

    private DateTime Now()
    {
        return _timeProvider.GetUtcNow().UtcDateTime;
    }

    // Under _lock.
    private ResponseSession? OwnSession()
    {
        return _ownSessionID is { } id ? _sessionList.FirstOrDefault(x => x.SessionID == id) : null;
    }

    // Under _lock. The session this device is in is the one that holds it; that session names the active device.
    private void SetSessionList(List<ResponseSession> sessionList)
    {
        _sessionList = [.. sessionList];
        ResponseSession? own = _deviceID is { } deviceID ? sessionList.FirstOrDefault(x => x.MemberList.Any(y => y.DeviceID == deviceID)) : null;
        bool left = _ownSessionID is not null && own is null;
        _ownSessionID = own?.SessionID;
        _activeDeviceID = own?.MemberList.FirstOrDefault(x => x.IsActive)?.DeviceID;
        _hasSession = own is not null;

        // A session this device is no longer in has nothing to show.
        if (left || own is null)
        {
            ForgetRemote();
            _floorSeconds = 0;
        }
    }

    private void OnSessionListChanged(List<ResponseSession> sessionList)
    {
        lock (_lock) SetSessionList(sessionList);

        Changed?.Invoke();
    }

    // A report older than the one held for the same active device is a late message. A new active device starts again at any number.
    private void OnPlayerStateChanged(ResponsePlayerState state)
    {
        lock (_lock)
        {
            if (_remote is { } held && held.State.ActiveDeviceID == state.ActiveDeviceID && state.StateRevision < held.State.StateRevision) return;

            // A report that is behind what was shown by a moment is a delay; one that is further behind (or of another item) is a seek.
            bool sameItem = _remote?.State.CurrentItemID == state.CurrentItemID;
            double behind = _floorSeconds - state.PositionSeconds;
            if (!(sameItem && behind is > 0 and <= PresentationConstants.RemotePositionToleranceSeconds)) _floorSeconds = state.PositionSeconds;

            _remote = new(state, Now());
            _activeDeviceID = state.ActiveDeviceID;
            _hasSession = true;
        }

        Changed?.Invoke();
    }

    // The session is over: the state goes, the local copy of the queue stays.
    private void OnSessionEnded()
    {
        lock (_lock)
        {
            ForgetRemote();
            _activeDeviceID = null;
            _hasSession = false;
            _floorSeconds = 0;
        }

        Changed?.Invoke();
    }

    private void OnDisconnected()
    {
        lock (_lock)
        {
            ForgetRemote();
            _activeDeviceID = null;
            _hasSession = false;
            _sessionList = [];
            _ownSessionID = null;
            _floorSeconds = 0;
        }

        Changed?.Invoke();
    }

    private void OnQueueSnapshot(ResponseQueue queue)
    {
        lock (_lock)
        {
            if (_registering)
            {
                _pendingSnapshot = queue;
                return;
            }
        }

        Enqueue(() => ApplySnapshot(queue));
    }

    private async Task ApplySnapshot(ResponseQueue queue)
    {
        await _serviceQueue.ReplaceWithSnapshot(queue, Role == PlaybackRoleEnum.Active);
    }

    private async Task RequestSnapshot()
    {
        ResponseQueue? snapshot = await _serviceMediaHub.Invoke<ResponseQueue>(MediaHubMethodEnum.RequestSnapshot, null);
        if (snapshot is not null) await ApplySnapshot(snapshot);
    }

    private void Enqueue(Func<Task> work)
    {
        lock (_lock) _tail = Chain(_tail, work);
    }

    // What failed is named by its type only: a message could hold a queue.
    private async Task Chain(Task previous, Func<Task> work)
    {
        await previous;
        try
        {
            await work();
        }
        catch (Exception exception)
        {
            _logger.LogError("A step of the live session failed ({ExceptionType}).", exception.GetType().Name);
        }
    }
}
