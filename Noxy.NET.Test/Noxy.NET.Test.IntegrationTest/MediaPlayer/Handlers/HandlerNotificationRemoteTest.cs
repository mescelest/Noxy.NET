using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.API.Handlers.Remote;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Handlers;

public class HandlerNotificationRemoteTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly Guid SessionID = Guid.CreateVersion7();

    private readonly FakeHubContext _hub = new();
    private readonly DeviceRegistryService _registry = new(Options.Create(new ConfigRemote()));

    // Two devices of the account sit in the session (connections "in-1" and "in-2"); a third one is in another session.
    private async Task SeedDevices()
    {
        foreach ((string name, Guid? sessionID) in new (string, Guid?)[] { ("in-1", SessionID), ("in-2", SessionID), ("out", Guid.CreateVersion7()) })
        {
            Guid deviceID = Guid.CreateVersion7();
            await _registry.Register(UserID, new() { DeviceID = deviceID, Name = name }, name);
            _registry.SetSession(UserID, deviceID, sessionID);
        }
    }

    private void AssertPushedToTheSession(MediaHubEventEnum eventKind, params object?[] expectedArgumentList)
    {
        (string target, string method, object?[] argumentList, CancellationToken token) = Assert.Single(_hub.SendList);
        Assert.Equal(["in-1", "in-2"], target.Split(',').Order());
        Assert.Equal(eventKind.ToString(), method);
        Assert.Equal(expectedArgumentList, argumentList);
        Assert.Equal(Token, token);
    }

    private void AssertPushed(MediaHubEventEnum eventKind, params object?[] expectedArgumentList)
    {
        (string userID, string method, object?[] argumentList, CancellationToken token) = Assert.Single(_hub.SendList);
        Assert.Equal(UserID.ToString(), userID);
        Assert.Equal(eventKind.ToString(), method);
        Assert.Equal(expectedArgumentList, argumentList);
        Assert.Equal(Token, token);
    }

    [Fact]
    public async Task SessionListChanged_PushesTheListToEveryDeviceOfThatUser()
    {
        List<ResponseSession> list = [new() { SessionID = SessionID, Title = "Title", Artist = null, AlbumID = null, IsPlaying = true, MemberList = [new() { DeviceID = Guid.CreateVersion7(), Name = "Laptop", IsActive = true }] }];

        await new HandlerNotificationSessionListChanged(_hub, new FakeLogger<HandlerNotificationSessionListChanged>()).Handle(new(UserID, list), Token);

        AssertPushed(MediaHubEventEnum.SessionListChanged, list);
    }

    [Fact]
    public async Task PlayerStateChanged_PushesTheStateToTheDevicesOfThatSessionOnly()
    {
        await SeedDevices();
        ResponsePlayerState state = new()
        {
            ActiveDeviceID = null,
            StateRevision = 1,
            IsPlaying = false,
            PositionSeconds = 0,
            ServerTime = DateTime.UtcNow,
            Volume = 10,
            Shuffle = ShuffleModeEnum.Off,
            Repeat = RepeatModeEnum.No,
            CurrentItemID = null,
            Title = null,
            Artist = null,
            AlbumID = null
        };

        await new HandlerNotificationPlayerStateChanged(_hub, _registry, new FakeLogger<HandlerNotificationPlayerStateChanged>()).Handle(new(UserID, SessionID, state), Token);

        AssertPushedToTheSession(MediaHubEventEnum.PlayerStateChanged, state);
    }

    [Fact]
    public async Task QueueChanged_PushesTheDeltaToTheDevicesOfThatSessionOnly()
    {
        await SeedDevices();
        ResponseQueueDelta delta = new() { QueueRevision = 2, Edit = QueueEditEnum.Advance };

        await new HandlerNotificationQueueChanged(_hub, _registry, new FakeLogger<HandlerNotificationQueueChanged>()).Handle(new(UserID, SessionID, delta), Token);

        AssertPushedToTheSession(MediaHubEventEnum.QueueChanged, delta);
    }

    [Fact]
    public async Task QueueSnapshot_PushesTheQueueToTheDevicesOfThatSessionOnly()
    {
        await SeedDevices();
        ResponseQueue queue = new() { QueueRevision = 1, Source = null, HistoryList = [], Current = new(Guid.CreateVersion7(), Guid.CreateVersion7()), UserQueueList = [], SourceList = [] };

        await new HandlerNotificationQueueSnapshot(_hub, _registry, new FakeLogger<HandlerNotificationQueueSnapshot>()).Handle(new(UserID, SessionID, queue), Token);

        AssertPushedToTheSession(MediaHubEventEnum.QueueSnapshot, queue);
    }

    [Fact]
    public async Task SessionEnded_PushesTheEventWithNoPayloadToTheDevicesOfThatSessionOnly()
    {
        await SeedDevices();

        await new HandlerNotificationSessionEnded(_hub, _registry, new FakeLogger<HandlerNotificationSessionEnded>()).Handle(new(UserID, SessionID), Token);

        AssertPushedToTheSession(MediaHubEventEnum.SessionEnded);
    }

    [Fact]
    public async Task TransferFailed_PushesTheEventWithNoPayloadToTheDevicesOfThatSessionOnly()
    {
        await SeedDevices();

        await new HandlerNotificationTransferFailed(_hub, _registry, new FakeLogger<HandlerNotificationTransferFailed>()).Handle(new(UserID, SessionID), Token);

        AssertPushedToTheSession(MediaHubEventEnum.TransferFailed);
    }

    [Fact]
    public async Task EveryRemoteHandler_WhenThePushThrows_DoesNotThrowAndLogsAWarning()
    {
        _hub.Failure = new InvalidOperationException("The connection is gone.");
        FakeLogger<HandlerNotificationSessionEnded> logger = new();
        await SeedDevices();

        await new HandlerNotificationSessionEnded(_hub, _registry, logger).Handle(new(UserID, SessionID), Token);

        Assert.Empty(_hub.SendList);
        Assert.Contains(logger.EntryList, x => x.Level == LogLevel.Warning);
    }
}
