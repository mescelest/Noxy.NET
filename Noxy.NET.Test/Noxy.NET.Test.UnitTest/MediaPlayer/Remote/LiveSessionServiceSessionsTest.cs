using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Notifications.Remote;
using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Remote;

// Several live sessions of one account: a device is in at most one, and nothing of one session reaches another.
public class LiveSessionServiceSessionsTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakePublisher _publisher = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeStore _store = new();
    private readonly ConfigRemote _config = new() { ActiveGraceSeconds = 10, IdleTeardownMinutes = 10, HistoryLimit = 50, MaxQueueLength = 100, TransferTimeoutSeconds = 5 };
    private readonly DeviceRegistryService _registry;
    private readonly LiveSessionService _service;

    public LiveSessionServiceSessionsTest()
    {
        _registry = new(Options.Create(_config));
        _service = new(_registry, Options.Create(_config), _time, _publisher, new FakeUnitOfWorkFactory(_store), NullLogger<LiveSessionService>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<Guid> Device(Guid? userID = null)
    {
        Guid deviceID = Guid.CreateVersion7();
        await _registry.Register(userID ?? UserID, new() { DeviceID = deviceID, Name = "Device" }, $"c-{deviceID}");
        return deviceID;
    }

    private QueueItem Item(Guid? userID = null)
    {
        EntityMediaFile file = new() { FilePath = $"{Guid.CreateVersion7()}.mp3", ContentType = "audio/mpeg", SizeBytes = 1, ContentHash = new('a', 64), UserID = userID ?? UserID };
        _store.MediaFileList.Add(file);

        return new(Guid.CreateVersion7(), file.ID);
    }

    private static RequestReportPlayerState Report(long revision, bool playing = true, string? title = null)
    {
        return new() { StateRevision = revision, IsPlaying = playing, PositionSeconds = 5, Volume = 40, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No, Title = title };
    }

    private RequestClaimActive ClaimRequest(bool playing = true, Guid? userID = null)
    {
        return new() { State = Report(1, playing), Queue = new() { QueueRevision = 0, Source = null, HistoryList = [], Current = Item(userID), UserQueueList = [], SourceList = [Item(userID)] } };
    }

    // A device that plays: its own session.
    private async Task<Guid> Player(Guid? userID = null)
    {
        Guid deviceID = await Device(userID);
        Assert.True(await _service.Claim(userID ?? UserID, deviceID, ClaimRequest(userID: userID)));
        _publisher.PublishedList.Clear();

        return deviceID;
    }

    [Fact]
    public async Task TwoDevices_ClaimSeparately_MakeTwoSessions()
    {
        Guid one = await Player();
        Guid two = await Player();

        Guid? sessionOne = _service.GetSessionID(UserID, one);
        Guid? sessionTwo = _service.GetSessionID(UserID, two);

        Assert.NotNull(sessionOne);
        Assert.NotEqual(sessionOne, sessionTwo);
        Assert.Equal(2, _service.GetSessionList(UserID).Count);
        Assert.Equal(one, _service.GetActiveDeviceID(UserID, one));
        Assert.Equal(two, _service.GetActiveDeviceID(UserID, two));
    }

    [Fact]
    public async Task Edit_OnOneSession_DoesNotTouchTheOther()
    {
        Guid one = await Player();
        Guid two = await Player();
        QueueItem? untouched = _service.GetQueue(UserID, two)?.Current;
        EntityMediaFile file = _store.MediaFileList.First();

        await _service.Edit(UserID, one, new() { Edit = QueueEditEnum.PlayNext, ItemID = Guid.CreateVersion7(), MediaFileID = file.ID }, Token);

        Assert.Single(_service.GetQueue(UserID, one)?.UserQueueList ?? []);
        Assert.Empty(_service.GetQueue(UserID, two)?.UserQueueList ?? []);
        Assert.Equal(untouched, _service.GetQueue(UserID, two)?.Current);
        NotificationQueueChanged pushed = Assert.Single(_publisher.GetList<NotificationQueueChanged>());
        Assert.Equal(_service.GetSessionID(UserID, one), pushed.SessionID);
    }

    [Fact]
    public async Task Join_MovesTheDevice_AndPublishesTheSessionList()
    {
        Guid player = await Player();
        Guid joiner = await Player();
        Guid target = _service.GetSessionID(UserID, player) ?? throw new InvalidOperationException("No session.");

        Assert.True(await _service.Join(UserID, joiner, target));

        Assert.Equal(target, _service.GetSessionID(UserID, joiner));
        Assert.Equal(player, _service.GetActiveDeviceID(UserID, joiner));
        ResponseSession session = Assert.Single(Assert.Single(_publisher.GetList<NotificationSessionListChanged>().TakeLast(1)).SessionList);
        Assert.Equal(2, session.MemberList.Count);
        Assert.Single(session.MemberList, x => x.IsActive);
    }

    [Fact]
    public async Task Join_AnEndedSession_ReturnsFalse_AndChangesNothing()
    {
        Guid player = await Player();
        Guid joiner = await Device();
        Guid target = _service.GetSessionID(UserID, player) ?? throw new InvalidOperationException("No session.");
        await _service.Leave(UserID, player);

        Assert.False(await _service.Join(UserID, joiner, target));

        Assert.Null(_service.GetSessionID(UserID, joiner));
    }

    [Fact]
    public async Task Join_TheSessionOfAnotherUser_ReturnsFalse()
    {
        Guid other = Guid.CreateVersion7();
        Guid theirs = await Player(other);
        Guid mine = await Device();
        Guid target = _service.GetSessionID(other, theirs) ?? throw new InvalidOperationException("No session.");

        Assert.False(await _service.Join(UserID, mine, target));

        Assert.Null(_service.GetSessionID(UserID, mine));
    }

    [Fact]
    public async Task Leave_AsAController_KeepsTheSessionRunning()
    {
        Guid player = await Player();
        Guid controller = await Device();
        await _service.Join(UserID, controller, _service.GetSessionID(UserID, player) ?? Guid.Empty);

        await _service.Leave(UserID, controller);

        Assert.Null(_service.GetSessionID(UserID, controller));
        Assert.Equal(player, _service.GetActiveDeviceID(UserID, player));
        Assert.Single(_service.GetSessionList(UserID));
    }

    [Fact]
    public async Task Leave_AsTheActiveDevice_StopsItPlaying_AndTheSessionStaysForTheOthers()
    {
        Guid player = await Player();
        Guid controller = await Device();
        await _service.Join(UserID, controller, _service.GetSessionID(UserID, player) ?? Guid.Empty);
        _publisher.PublishedList.Clear();

        await _service.Leave(UserID, player);

        Assert.Null(_service.GetActiveDeviceID(UserID, controller));
        Assert.False(_service.GetState(UserID, controller)?.IsPlaying);
        Assert.NotNull(_service.GetQueue(UserID, controller));
        Assert.Null(Assert.Single(_publisher.GetList<NotificationPlayerStateChanged>()).State.ActiveDeviceID);
    }

    [Fact]
    public async Task Leave_TheLastMember_EndsTheSessionAtOnce()
    {
        Guid player = await Player();
        Guid sessionID = _service.GetSessionID(UserID, player) ?? Guid.Empty;

        await _service.Leave(UserID, player);

        Assert.Empty(_service.GetSessionList(UserID));
        Assert.Equal(sessionID, Assert.Single(_publisher.GetList<NotificationSessionEnded>()).SessionID);
    }

    [Fact]
    public async Task Rejoin_WithinTheGracePeriod_PutsTheDeviceBackInItsSession()
    {
        Guid player = await Player();
        Guid controller = await Device();
        Guid sessionID = _service.GetSessionID(UserID, player) ?? Guid.Empty;
        await _service.Join(UserID, controller, sessionID);
        await _registry.Disconnect($"c-{controller}");
        _time.Advance(TimeSpan.FromSeconds(5));
        await _registry.Register(UserID, new() { DeviceID = controller, Name = "Device" }, "c-new");

        Guid? rejoined = await _service.Rejoin(UserID, controller);

        Assert.Equal(sessionID, rejoined);
        Assert.Equal(sessionID, _service.GetSessionID(UserID, controller));
    }

    [Fact]
    public async Task Rejoin_AfterTheGracePeriod_ReturnsNull()
    {
        Guid player = await Player();
        Guid controller = await Device();
        await _service.Join(UserID, controller, _service.GetSessionID(UserID, player) ?? Guid.Empty);
        await _registry.Disconnect($"c-{controller}");
        _time.Advance(TimeSpan.FromSeconds(11));
        await _registry.Register(UserID, new() { DeviceID = controller, Name = "Device" }, "c-new");

        Assert.Null(await _service.Rejoin(UserID, controller));
        Assert.Null(_service.GetSessionID(UserID, controller));
    }

    [Fact]
    public async Task Transfer_ToADeviceOfAnotherSession_IsRefused()
    {
        Guid one = await Player();
        Guid two = await Player();
        FakeTransferDevices devices = new();

        Assert.False(await _service.Transfer(UserID, one, two, devices.RequestFinalState, devices.Start));

        Assert.Empty(devices.FinalStateRequestList);
    }

    [Fact]
    public async Task Report_RoutineProgress_PublishesNoSessionList_ButAChangeOfTitleDoes()
    {
        Guid player = await Player();

        await _service.Report(UserID, player, Report(2));
        Assert.Empty(_publisher.GetList<NotificationSessionListChanged>());

        await _service.Report(UserID, player, Report(3, title: "Another song"));

        Assert.Equal("Another song", Assert.Single(Assert.Single(_publisher.GetList<NotificationSessionListChanged>()).SessionList).Title);
    }

    [Fact]
    public async Task Idle_IsPerSession_OneEndsAndTheOtherStays()
    {
        Guid paused = await Player();
        await _service.Report(UserID, paused, Report(2, false));
        Guid playing = await Player();

        _time.Advance(TimeSpan.FromMinutes(11));

        Assert.Null(_service.GetSessionID(UserID, paused));
        Assert.NotNull(_service.GetSessionID(UserID, playing));
        Assert.Single(_publisher.GetList<NotificationSessionEnded>());
    }

    [Fact]
    public async Task ASessionOfOneUser_IsNeverInTheListOfAnother()
    {
        await Player();
        Guid other = Guid.CreateVersion7();
        await Player(other);

        Assert.Single(_service.GetSessionList(UserID));
        Assert.Single(_service.GetSessionList(other));
    }
}
