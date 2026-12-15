using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class RemotePlaybackServiceTest
{
    private readonly FakeMediaHubService _hub = new() { IsConnected = true };
    private readonly FakeDeviceStore _storeDevice = new();
    private readonly FakeQueueService _queue = new();
    private readonly FakeSettingService _setting = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeLogger<RemotePlaybackService> _logger = new();
    private readonly DeviceService _serviceDevice;
    private readonly RemotePlaybackService _service;
    private int _changedCount;

    public RemotePlaybackServiceTest()
    {
        _serviceDevice = new(_storeDevice);
        _service = new(_hub, _serviceDevice, _queue, _setting, _time, _logger);
        _service.Changed += () => _changedCount++;
    }

    private static ResponseDevice Device(Guid id, string name, bool isActive)
    {
        return new() { DeviceID = id, Name = name, IsActive = isActive };
    }

    private static ResponseSession SessionOf(params ResponseDevice[] memberList)
    {
        return new() { SessionID = Guid.CreateVersion7(), Title = null, Artist = null, AlbumID = null, IsPlaying = false, MemberList = [.. memberList] };
    }

    private static ResponseRegistration Registration(params ResponseSession[] sessionList)
    {
        return new() { SessionList = [.. sessionList], Queue = null, State = null };
    }

    private static ResponsePlayerState State(Guid? activeDeviceID, long revision, bool isPlaying = true, double position = 10, Guid? itemID = null)
    {
        return new()
        {
            ActiveDeviceID = activeDeviceID, StateRevision = revision, IsPlaying = isPlaying, PositionSeconds = position, ServerTime = DateTime.UtcNow, Volume = 50, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No, CurrentItemID = itemID,
            Title = "Title", Artist = null
        };
    }

    private static ResponseQueue Queue(long revision)
    {
        return new() { QueueRevision = revision, Source = null, HistoryList = [], Current = null, UserQueueList = [], SourceList = [] };
    }

    private async Task<Guid> Connect(params ResponseDevice[] otherDeviceList)
    {
        Guid me = await _serviceDevice.GetDeviceID();
        _hub.InvokeHandler = (method, _) => method == MediaHubMethodEnum.RegisterDevice ? Registration(SessionOf([Device(me, "Me", false), .. otherDeviceList])) : null;
        _hub.RaiseConnected();

        return me;
    }

    // The sessions the server answers a registering device with, and what it answers to a join.
    private async Task<Guid> ConnectWith(params ResponseSession[] sessionList)
    {
        Guid me = await _serviceDevice.GetDeviceID();
        _hub.InvokeHandler = (method, _) => method switch
        {
            MediaHubMethodEnum.RegisterDevice => Registration(sessionList),
            MediaHubMethodEnum.JoinSession => true,
            _ => null
        };
        _hub.RaiseConnected();

        return me;
    }

    #region -- Registering --

    [Fact]
    public async Task Rename_SendsTheStoredName()
    {
        await Connect();
        await _serviceDevice.SetName("Kitchen");

        await _service.Rename();

        Assert.Equal("Kitchen", Assert.Single(_hub.ArgumentList(MediaHubMethodEnum.RenameDevice)));
    }

    [Fact]
    public async Task Rename_WhenTheHubIsNotUp_SendsNothing()
    {
        _hub.IsConnected = false;

        await _service.Rename();

        Assert.Empty(_hub.ArgumentList(MediaHubMethodEnum.RenameDevice));
    }

    [Fact]
    public async Task Rename_WhenTheServerRefusesOrTheConnectionDies_DoesNotThrow()
    {
        await Connect();
        _hub.InvokeHandler = (_, _) => throw new TimeoutException();

        await _service.Rename();

        Assert.Single(_hub.ArgumentList(MediaHubMethodEnum.RenameDevice));
    }

    [Fact]
    public async Task Register_SendsTheDeviceIDAndName_OnEveryConnection()
    {
        Guid me = await Connect();
        await _serviceDevice.SetName("Kitchen");
        _hub.RaiseConnected();

        List<RequestRegisterDevice> requestList = _hub.ArgumentList(MediaHubMethodEnum.RegisterDevice).Cast<RequestRegisterDevice>().ToList();
        Assert.Equal(2, requestList.Count);
        Assert.All(requestList, x => Assert.Equal(me, x.DeviceID));
        Assert.Equal($"{Environment.MachineName} {me.ToString("N")[..4]}", requestList[0].Name);
        Assert.Equal("Kitchen", requestList[1].Name);
    }

    [Fact]
    public async Task Registered_IsRaisedWhenRegisteringFinished_ButNotWhenTheHubIsNotUp()
    {
        int registered = 0;
        _service.Registered += () => registered++;
        await Connect();
        Assert.Equal(1, registered);

        _hub.IsConnected = false;
        _hub.InvokeHandler = (_, _) => null;
        await _service.Register();

        Assert.Equal(1, registered);
    }

    [Fact]
    public async Task Register_StoresTheDeviceList_AndWhoIsActive()
    {
        Guid other = Guid.NewGuid();
        await Connect(Device(other, "Phone", true));

        Assert.Equal(2, _service.DeviceList.Count);
        Assert.Equal(other, _service.ActiveDeviceID);
        Assert.True(_service.HasSession);
        Assert.Equal(PlaybackRoleEnum.Controller, _service.Role);
        Assert.True(_changedCount > 0);
    }

    [Fact]
    public async Task Register_WhenTheHubIsNotUp_ChangesNothing()
    {
        _hub.IsConnected = false;

        await _service.Register();

        Assert.Empty(_service.DeviceList);
        Assert.Equal(PlaybackRoleEnum.Local, _service.Role);
    }

    [Fact]
    public async Task Register_WhenTheServerRefuses_IsLoggedByTypeOnly_AndTheLaterStepsStillRun()
    {
        _hub.InvokeHandler = (_, _) => throw new InvalidOperationException("secret detail");
        _hub.RaiseConnected();
        Guid other = Guid.NewGuid();

        _hub.RaiseSessionListChanged([SessionOf(Device(other, "Phone", true))]);

        Assert.Single(_service.SessionList);
        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Error);
        Assert.DoesNotContain(_logger.EntryList, x => x.Message.Contains("secret"));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task ASessionListPush_ReplacesTheList_AndTheOwnSessionIsTheOneHoldingThisDevice()
    {
        Guid me = await Connect();
        Guid other = Guid.NewGuid();
        ResponseSession own = SessionOf(Device(me, "Me", false), Device(other, "Phone", true));

        _hub.RaiseSessionListChanged([SessionOf(Device(Guid.NewGuid(), "Tablet", true)), own]);

        Assert.Equal(own.SessionID, _service.OwnSessionID);
        Assert.Equal(2, _service.SessionList.Count);

        Assert.Equal(other, _service.ActiveDeviceID);
        Assert.Equal(2, _service.DeviceList.Count);
    }

    #endregion -- Registering --

    #region -- Joining --

    private static ResponseSession Running()
    {
        return SessionOf(Device(Guid.NewGuid(), "Living room PC", true), Device(Guid.NewGuid(), "Phone", false));
    }

    [Fact]
    public async Task Register_JoinMode_OneCandidate_JoinsItWithoutAsking()
    {
        ResponseSession running = Running();
        List<List<ResponseSession>> promptList = [];
        _service.JoinPromptRequested += promptList.Add;

        await ConnectWith(running);

        Assert.Equal([running.SessionID], _hub.ArgumentList(MediaHubMethodEnum.JoinSession).Cast<Guid>());
        Assert.Empty(promptList);
    }

    [Fact]
    public async Task Register_JoinMode_TwoCandidates_AsksInsteadOfJoining()
    {
        List<List<ResponseSession>> promptList = [];
        _service.JoinPromptRequested += promptList.Add;

        await ConnectWith(Running(), Running());

        Assert.Equal(2, Assert.Single(promptList).Count);
    }

    [Fact]
    public async Task Register_AskMode_OneCandidate_Asks()
    {
        _setting.SessionJoinMode = SessionJoinModeEnum.Ask;
        List<List<ResponseSession>> promptList = [];
        _service.JoinPromptRequested += promptList.Add;

        await ConnectWith(Running());

        Assert.Single(Assert.Single(promptList));
    }

    [Fact]
    public async Task Register_OwnMode_NeitherJoinsNorAsks()
    {
        _setting.SessionJoinMode = SessionJoinModeEnum.Own;
        List<List<ResponseSession>> promptList = [];
        _service.JoinPromptRequested += promptList.Add;

        await ConnectWith(Running());

        Assert.Empty(promptList);
        Assert.Null(_service.OwnSessionID);
    }

    [Fact]
    public async Task Register_StayingSolo_IsNotAskedAgainOnTheSameConnection()
    {
        List<List<ResponseSession>> promptList = [];
        _service.JoinPromptRequested += promptList.Add;
        await ConnectWith(Running(), Running());
        await _service.Register();

        await _service.Register();

        Assert.Single(promptList);
    }

    [Fact]
    public async Task Register_WhenAlreadyInASession_DoesNotDecideAnything()
    {
        List<List<ResponseSession>> promptList = [];
        _service.JoinPromptRequested += promptList.Add;
        Guid me = await _serviceDevice.GetDeviceID();

        await ConnectWith(SessionOf(Device(me, "Me", false), Device(Guid.NewGuid(), "Phone", true)), Running(), Running());

        Assert.Empty(promptList);
    }

    [Fact]
    public async Task Leave_KeepsWhereTheSessionWas()
    {
        await Connect(Device(Guid.NewGuid(), "Phone", true));
        _hub.RaisePlayerStateChanged(State(_service.ActiveDeviceID, 1, true, 10));
        _time.Now = _time.Now.AddSeconds(5);

        await _service.Leave();

        Assert.Equal(TimeSpan.FromSeconds(15), _service.LeftPosition);
    }

    [Fact]
    public async Task Leave_MakesThisDeviceAlone_AtOnce()
    {
        Guid me = await Connect(Device(Guid.NewGuid(), "Phone", true));
        Assert.Equal(PlaybackRoleEnum.Controller, _service.Role);

        await _service.Leave();

        Assert.Null(_service.OwnSessionID);
        Assert.Equal(PlaybackRoleEnum.Local, _service.Role);
        Assert.Empty(_service.DeviceList);
        Assert.NotEqual(Guid.Empty, me);
    }

    #endregion -- Joining --

    #region -- State --

    [Fact]
    public async Task AStatePush_ReplacesRemote_AndRaisesChanged()
    {
        Guid other = Guid.NewGuid();
        await Connect();
        int before = _changedCount;

        _hub.RaisePlayerStateChanged(State(other, 5, position: 42));

        Assert.Equal(42, _service.Remote?.State.PositionSeconds);
        Assert.Equal(_time.Now.UtcDateTime, _service.Remote?.ReceivedAt);
        Assert.True(_changedCount > before);
        Assert.True(_service.HasSession);
    }

    [Fact]
    public async Task AStalePush_WithALowerRevisionFromTheSameDevice_IsDropped()
    {
        Guid other = Guid.NewGuid();
        await Connect();
        _hub.RaisePlayerStateChanged(State(other, 5, position: 42));
        int before = _changedCount;

        _hub.RaisePlayerStateChanged(State(other, 4, position: 1));

        Assert.Equal(42, _service.Remote?.State.PositionSeconds);
        Assert.Equal(before, _changedCount);
    }

    [Fact]
    public async Task AStatePush_FromANewActiveDevice_IsAcceptedWhateverItsRevision()
    {
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        await Connect();
        _hub.RaisePlayerStateChanged(State(first, 50, position: 42));

        _hub.RaisePlayerStateChanged(State(second, 1, position: 7));

        Assert.Equal(7, _service.Remote?.State.PositionSeconds);
        Assert.Equal(second, _service.ActiveDeviceID);
    }

    [Fact]
    public async Task Role_IsControllerWhenAnotherDeviceIsActive_ActiveWhenThisOne_LocalOtherwise_AndLocalWhenOffline()
    {
        Guid me = await Connect();
        Assert.Equal(PlaybackRoleEnum.Local, _service.Role);

        _hub.RaisePlayerStateChanged(State(Guid.NewGuid(), 1));
        Assert.Equal(PlaybackRoleEnum.Controller, _service.Role);

        _hub.RaisePlayerStateChanged(State(me, 1));
        Assert.Equal(PlaybackRoleEnum.Active, _service.Role);

        _hub.IsConnected = false;
        Assert.Equal(PlaybackRoleEnum.Local, _service.Role);
    }

    [Fact]
    public async Task MarkActive_MakesThisDeviceActiveAtOnce()
    {
        await Connect();

        _service.MarkActive();

        Assert.Equal(PlaybackRoleEnum.Active, _service.Role);
        Assert.True(_service.HasSession);
    }

    [Fact]
    public async Task Disconnected_ClearsTheSession_AndTheRoleIsLocal()
    {
        Guid other = Guid.NewGuid();
        await Connect(Device(other, "Phone", true));
        _hub.RaisePlayerStateChanged(State(other, 1));

        _hub.IsConnected = false;
        _hub.RaiseDisconnected();

        Assert.Null(_service.Remote);
        Assert.Null(_service.ActiveDeviceID);
        Assert.False(_service.HasSession);
        Assert.Equal(PlaybackRoleEnum.Local, _service.Role);
    }

    [Fact]
    public async Task SessionEnded_ClearsRemoteAndTheSession_ButKeepsTheLocalQueue()
    {
        Guid other = Guid.NewGuid();
        await Connect();
        _hub.RaisePlayerStateChanged(State(other, 1));
        int before = _changedCount;

        _hub.RaiseSessionEnded();

        Assert.Null(_service.Remote);
        Assert.False(_service.HasSession);
        Assert.Null(_service.ActiveDeviceID);
        Assert.Equal(PlaybackRoleEnum.Local, _service.Role);
        Assert.True(_changedCount > before);
        Assert.Empty(_queue.SnapshotList);
        Assert.Equal(0, _queue.ClearCount);
    }

    [Fact]
    public async Task ATransferFailedPush_IsForwarded()
    {
        int failed = 0;
        _service.TransferFailed += () => failed++;

        _hub.RaiseTransferFailed();

        Assert.Equal(1, failed);
        await Task.CompletedTask;
    }

    #endregion -- State --

    #region -- The queue --

    [Fact]
    public async Task AQueueChangedPush_IsHandedToTheQueueService()
    {
        await Connect();
        ResponseQueueDelta delta = new() { QueueRevision = 3, Edit = QueueEditEnum.Advance };

        _hub.RaiseQueueChanged(delta);

        Assert.Equal([delta], _queue.DeltaList);
    }

    [Fact]
    public async Task Deltas_ReachTheQueueService_InTheOrderTheyArrived()
    {
        await Connect();

        for (int revision = 1; revision <= 20; revision++) _hub.RaiseQueueChanged(new() { QueueRevision = revision, Edit = QueueEditEnum.Advance });

        Assert.Equal(Enumerable.Range(1, 20).Select(x => (long)x), _queue.DeltaList.Select(x => x.QueueRevision));
    }

    [Fact]
    public async Task AGap_RequestsASnapshot_AndHandsItToTheQueueService()
    {
        await Connect();
        ResponseQueue snapshot = Queue(9);
        _hub.InvokeHandler = (method, _) => method == MediaHubMethodEnum.RequestSnapshot ? snapshot : null;

        _queue.RaiseGapDetected();

        Assert.Single(_hub.ArgumentList(MediaHubMethodEnum.RequestSnapshot));
        Assert.Equal([(snapshot, false)], _queue.SnapshotList);
    }

    [Fact]
    public async Task ASnapshot_OnAController_ReplacesTheCopy_AndOnTheActiveDevice_KeepsItsPointer()
    {
        Guid me = await Connect();
        _hub.RaisePlayerStateChanged(State(Guid.NewGuid(), 1));
        ResponseQueue forController = Queue(1);
        _hub.RaiseQueueSnapshot(forController);

        _hub.RaisePlayerStateChanged(State(me, 1));
        ResponseQueue forActive = Queue(2);
        _hub.RaiseQueueSnapshot(forActive);

        Assert.Equal([(forController, false), (forActive, true)], _queue.SnapshotList);
    }

    // The device registers into a session the server says it is in, with the queue and state of it in the answer.
    private async Task<Guid> ConnectIntoSession(ResponseQueue queue, ResponsePlayerState state, params ResponseDevice[] otherDeviceList)
    {
        Guid me = await _serviceDevice.GetDeviceID();
        ResponseSession session = SessionOf([Device(me, "Me", state.ActiveDeviceID == me), .. otherDeviceList]);
        _hub.InvokeHandler = (method, _) => method == MediaHubMethodEnum.RegisterDevice ? new ResponseRegistration { SessionList = [session], Queue = queue, State = state } : null;
        _hub.RaiseConnected();

        return me;
    }

    [Fact]
    public async Task TheQueueInTheRegistrationAnswer_OfASessionSomebodyPlays_IsTaken()
    {
        Guid other = Guid.NewGuid();
        ResponseQueue sessionQueue = Queue(4);

        await ConnectIntoSession(sessionQueue, State(other, 3), Device(other, "Phone", true));

        Assert.Equal([(sessionQueue, false)], _queue.SnapshotList);
    }

    // Also the case of a device that claimed while registering: the queue in the answer is from before the claim.
    [Fact]
    public async Task TheQueueInTheRegistrationAnswer_IsNotTaken_WhenThisDeviceIsTheActiveOne()
    {
        Guid me = await _serviceDevice.GetDeviceID();

        await ConnectIntoSession(Queue(4), State(me, 3));

        Assert.Equal(me, _service.ActiveDeviceID);
        Assert.Empty(_queue.SnapshotList);
    }

    [Fact]
    public async Task TheQueueInTheRegistrationAnswer_OfASessionNobodyPlays_IsNotTaken_SoThisDeviceKeepsItsOwnCopy()
    {
        await ConnectIntoSession(Queue(4), State(null, 3, false));

        Assert.Empty(_queue.SnapshotList);
    }

    [Fact]
    public async Task TheStateInTheRegistrationAnswer_IsShown()
    {
        Guid other = Guid.NewGuid();

        await ConnectIntoSession(Queue(4), State(other, 3, position: 42), Device(other, "Phone", true));

        Assert.Equal(42, _service.Remote?.State.PositionSeconds);
        Assert.Equal(PlaybackRoleEnum.Controller, _service.Role);
    }

    // A report that arrives before the answer is handled is newer than what the answer holds.
    [Fact]
    public async Task AStatePushedWhileRegistering_IsNotReplacedByTheOneInTheAnswer()
    {
        Guid me = await _serviceDevice.GetDeviceID();
        ResponseSession session = SessionOf(Device(me, "Me", false));
        _hub.InvokeHandler = (method, _) =>
        {
            if (method != MediaHubMethodEnum.RegisterDevice) return null;

            _hub.RaisePlayerStateChanged(State(me, 4));
            return new ResponseRegistration { SessionList = [session], Queue = Queue(4), State = State(null, 3, false) };
        };

        _hub.RaiseConnected();

        Assert.Equal(me, _service.ActiveDeviceID);
        Assert.Empty(_queue.SnapshotList);
    }

    #endregion -- The queue --

    #region -- Position --

    [Fact]
    public async Task GetPosition_AdvancesWhilePlaying_AndIsFrozenWhenPaused()
    {
        await Connect();
        _hub.RaisePlayerStateChanged(State(Guid.NewGuid(), 1));

        _time.Now = _time.Now.AddSeconds(5);
        Assert.Equal(TimeSpan.FromSeconds(15), _service.GetPosition());

        _hub.RaisePlayerStateChanged(State(_service.ActiveDeviceID, 2, false, 20));
        _time.Now = _time.Now.AddSeconds(30);
        Assert.Equal(TimeSpan.FromSeconds(20), _service.GetPosition());
    }

    [Fact]
    public async Task GetPosition_WithNoRemoteState_IsZero()
    {
        await Connect();

        Assert.Equal(TimeSpan.Zero, _service.GetPosition());
    }

    [Fact]
    public async Task GetPosition_NeverGoesBackwardsBetweenReports()
    {
        Guid other = Guid.NewGuid();
        Guid item = Guid.NewGuid();
        await Connect();
        _hub.RaisePlayerStateChanged(State(other, 1, true, 10, item));
        _time.Now = _time.Now.AddSeconds(5);
        Assert.Equal(TimeSpan.FromSeconds(15), _service.GetPosition());

        // The next report was made a moment before it arrived: it is behind what was shown.
        _hub.RaisePlayerStateChanged(State(other, 2, true, 14.2, item));

        Assert.True(_service.GetPosition() >= TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task GetPosition_FollowsASeekBack_ThatIsMoreThanADelay()
    {
        Guid other = Guid.NewGuid();
        Guid item = Guid.NewGuid();
        await Connect();
        _hub.RaisePlayerStateChanged(State(other, 1, true, 100, item));
        _time.Now = _time.Now.AddSeconds(5);
        Assert.Equal(TimeSpan.FromSeconds(105), _service.GetPosition());

        _hub.RaisePlayerStateChanged(State(other, 2, true, 20, item));

        Assert.Equal(TimeSpan.FromSeconds(20), _service.GetPosition());
    }

    [Fact]
    public async Task GetPosition_FollowsANewItem_EvenWhenItStartsBehind()
    {
        Guid other = Guid.NewGuid();
        await Connect();
        _hub.RaisePlayerStateChanged(State(other, 1, true, 100, Guid.NewGuid()));
        _time.Now = _time.Now.AddSeconds(1);
        Assert.Equal(TimeSpan.FromSeconds(101), _service.GetPosition());

        _hub.RaisePlayerStateChanged(State(other, 2, true, 0, Guid.NewGuid()));

        Assert.Equal(TimeSpan.Zero, _service.GetPosition());
    }

    #endregion -- Position --
}
