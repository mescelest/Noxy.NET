using System.Net;
using Microsoft.AspNetCore.SignalR;
using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class MediaHubRemoteTest
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(400);

    private static QueueItem Item(Guid mediaFileID)
    {
        return new(Guid.CreateVersion7(), mediaFileID);
    }

    private static RequestReportPlayerState Report(long revision, bool playing = true)
    {
        return new() { StateRevision = revision, IsPlaying = playing, PositionSeconds = 3, Volume = 50, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No };
    }

    private static RequestClaimActive ClaimRequest(Guid mediaFileID, QueueItem? current = null, bool playing = true, long revision = 1, int sourceCount = 2)
    {
        return new()
        {
            State = Report(revision, playing),
            Queue = new() { QueueRevision = 0, Source = null, HistoryList = [], Current = current ?? Item(mediaFileID), UserQueueList = [], SourceList = [.. Enumerable.Range(0, sourceCount).Select(_ => Item(mediaFileID))] }
        };
    }

    private static async Task<Guid> UploadMediaFile(MediaApiClient api, ApiAccount user)
    {
        HttpResponseMessage response = await api.Upload(user.Token, MediaApiClient.Mp3(301), "Media 1.mp3", "Media 1");
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        await api.WaitForMediaFileList(user.Token, 1);
        List<ResponseMediaFile> list = await api.GetMediaFileList(user.Token);
        return Assert.Single(list).ID;
    }

    [Fact]
    public async Task RegisterDevice_RegistersWithTheAuthenticatedUser_AndReturnsTheSessionsOfTheAccount()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient first = await HubClient.Connect(factory, user.Token, "Laptop");
        Assert.True(await first.Claim(ClaimRequest(mediaFileID)));

        await using HubClient second = await HubClient.Connect(factory, user.Token, "Phone", register: false);

        ResponseSession session = Assert.Single((await second.Register()).SessionList);
        ResponseDevice member = Assert.Single(session.MemberList);
        Assert.Equal("Laptop", member.Name);
        Assert.True(member.IsActive);
        Assert.True(session.IsPlaying);
    }

    // A push sent ahead of the answer can be handled after it, so the queue and state of the session a device is still in are part of the answer and are not pushed.
    [Fact]
    public async Task RegisterDevice_OfADeviceStillInASession_AnswersItsQueueAndState_AndPushesNoSnapshot()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient client = await HubClient.Connect(factory, user.Token, "Laptop");
        ResponseRegistration alone = await client.Register();
        QueueItem current = Item(mediaFileID);
        Assert.True(await client.Claim(ClaimRequest(mediaFileID, current)));
        // The claim's own push, waited for: a call that has returned does not mean the pushes sent before it have been handled.
        await client.Next<ResponseQueue>(MediaHubEventEnum.QueueSnapshot);

        ResponseRegistration again = await client.Register();

        Assert.Null(alone.Queue);
        Assert.Null(alone.State);
        Assert.Equal(current, again.Queue?.Current);
        Assert.NotNull(again.State);
        Assert.Null(again.State.ActiveDeviceID);
        Assert.True(await client.ReceivesNone(MediaHubEventEnum.QueueSnapshot, Short));
    }

    [Fact]
    public async Task RegisterDevice_WithAnInvalidRequest_ThrowsHubException()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await using HubClient client = await HubClient.Connect(factory, user.Token, "  ", register: false);

        await Assert.ThrowsAsync<HubException>(() => client.Register());
    }

    [Fact]
    public async Task JoinSession_SendsTheCallerTheSnapshotAndTheState_AndRegisteringAloneSendsNothing()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient active = await HubClient.Connect(factory, user.Token, "Laptop");
        QueueItem current = Item(mediaFileID);
        Assert.True(await active.Claim(ClaimRequest(mediaFileID, current)));

        await using HubClient joining = await HubClient.Connect(factory, user.Token, "Phone");
        Assert.True(await joining.ReceivesNone(MediaHubEventEnum.QueueSnapshot, Short));
        await joining.JoinSessionOf(active);

        ResponseQueue snapshot = await joining.Next<ResponseQueue>(MediaHubEventEnum.QueueSnapshot);
        ResponsePlayerState state = await joining.Next<ResponsePlayerState>(MediaHubEventEnum.PlayerStateChanged);
        Assert.Equal(current, snapshot.Current);
        Assert.Equal(active.DeviceID, state.ActiveDeviceID);
        Assert.True(state.IsPlaying);
    }

    [Fact]
    public async Task JoinSession_AnUnknownSession_ReturnsFalse()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await using HubClient client = await HubClient.Connect(factory, user.Token);

        Assert.False(await client.Join(Guid.CreateVersion7()));
    }

    [Fact]
    public async Task Disconnect_RemovesTheDeviceFromTheSession()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient first = await HubClient.Connect(factory, user.Token, "Laptop");
        await first.Claim(ClaimRequest(mediaFileID));
        await using HubClient second = await HubClient.Connect(factory, user.Token, "Phone");
        await second.JoinSessionOf(first);
        await first.Settle();

        await second.Stop();

        List<ResponseSession> list = await first.Next<List<ResponseSession>>(MediaHubEventEnum.SessionListChanged);
        while (list.Single().MemberList.Count != 1) list = await first.Next<List<ResponseSession>>(MediaHubEventEnum.SessionListChanged);

        Assert.Equal(first.DeviceID, Assert.Single(Assert.Single(list).MemberList).DeviceID);
    }

    [Fact]
    public async Task LeaveSession_TakesTheDeviceOutOfTheSession_AndItHearsNothingMoreOfIt()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient active = await HubClient.Connect(factory, user.Token, "Laptop");
        await active.Claim(ClaimRequest(mediaFileID));
        await using HubClient other = await HubClient.Connect(factory, user.Token, "Phone");
        await other.JoinSessionOf(active);

        await other.Leave();
        await other.Settle();
        await active.Report(Report(2, false));

        Assert.True(await other.ReceivesNone(MediaHubEventEnum.PlayerStateChanged, Short));
        Assert.Null(await other.RequestSnapshot());
    }

    [Fact]
    public async Task ClaimActive_Accepted_ReturnsTrue_AndRefused_ReturnsFalse()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient first = await HubClient.Connect(factory, user.Token, "Laptop");
        await using HubClient second = await HubClient.Connect(factory, user.Token, "Phone");

        Assert.True(await first.Claim(ClaimRequest(mediaFileID)));
        await second.JoinSessionOf(first);

        Assert.False(await second.Claim(ClaimRequest(mediaFileID)));
    }

    [Fact]
    public async Task TheHubAcceptsAClaimWithA20000ItemQueue()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient client = await HubClient.Connect(factory, user.Token);
        await using HubClient watcher = await HubClient.Connect(factory, user.Token, "Phone");

        Assert.True(await client.Claim(ClaimRequest(mediaFileID, sourceCount: 19_990)));
        await watcher.JoinSessionOf(client);

        ResponseQueue snapshot = await watcher.Next<ResponseQueue>(MediaHubEventEnum.QueueSnapshot);
        Assert.Equal(19_990, snapshot.SourceList.Count);
        Assert.Equal(19_990, (await watcher.RequestSnapshot())?.SourceList.Count);
    }

    [Fact]
    public async Task ReportState_FromTheActiveDevice_IsStoredAndPushed()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient active = await HubClient.Connect(factory, user.Token, "Laptop");
        await using HubClient watcher = await HubClient.Connect(factory, user.Token, "Phone");
        await active.Claim(ClaimRequest(mediaFileID));
        await watcher.JoinSessionOf(active);
        await watcher.Settle();

        await active.Report(Report(2, false));

        ResponsePlayerState state = await watcher.Next<ResponsePlayerState>(MediaHubEventEnum.PlayerStateChanged);
        Assert.False(state.IsPlaying);
        Assert.Equal(2, state.StateRevision);
    }

    [Fact]
    public async Task ReportState_FromANonActiveDevice_IsIgnored()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient active = await HubClient.Connect(factory, user.Token, "Laptop");
        await using HubClient other = await HubClient.Connect(factory, user.Token, "Phone");
        await active.Claim(ClaimRequest(mediaFileID));
        await other.JoinSessionOf(active);
        await active.Settle();

        await other.Report(Report(9, false));

        Assert.True(await active.ReceivesNone(MediaHubEventEnum.PlayerStateChanged, Short));
    }

    [Fact]
    public async Task ReportState_WithAnInvalidVolume_ThrowsHubException()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient active = await HubClient.Connect(factory, user.Token);
        await active.Claim(ClaimRequest(mediaFileID));
        RequestReportPlayerState bad = new() { StateRevision = 2, IsPlaying = true, PositionSeconds = 1, Volume = 500, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No };

        await Assert.ThrowsAsync<HubException>(() => active.Report(bad));
    }

    [Fact]
    public async Task EditQueue_FromAnyDevice_AppliesAPlayNext()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await UploadMediaFile(api, user);
        await using HubClient active = await HubClient.Connect(factory, user.Token, "Laptop");
        await using HubClient controller = await HubClient.Connect(factory, user.Token, "Phone");
        await active.Claim(ClaimRequest(mediaFileID));
        await controller.JoinSessionOf(active);
        await active.Settle();
        Guid itemID = Guid.CreateVersion7();

        await controller.Edit(new() { Edit = QueueEditEnum.PlayNext, ItemID = itemID, MediaFileID = mediaFileID });

        ResponseQueueDelta delta = await active.Next<ResponseQueueDelta>(MediaHubEventEnum.QueueChanged);
        Assert.Equal(QueueEditEnum.PlayNext, delta.Edit);
        Assert.Equal(itemID, delta.ItemID);
        Assert.Equal(itemID, Assert.Single((await controller.RequestSnapshot())?.UserQueueList ?? []).ItemID);
    }

    [Fact]
    public async Task EditQueue_ActiveOnlyKind_FromAnotherDevice_ThrowsHubException()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient active = await HubClient.Connect(factory, user.Token, "Laptop");
        await using HubClient other = await HubClient.Connect(factory, user.Token, "Phone");
        await active.Claim(ClaimRequest(mediaFileID));
        await other.JoinSessionOf(active);

        await Assert.ThrowsAsync<HubException>(() => other.Edit(new() { Edit = QueueEditEnum.Advance }));
    }

    [Fact]
    public async Task EditQueue_WithNoSession_ThrowsHubException()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        await using HubClient client = await HubClient.Connect(factory, user.Token);

        await Assert.ThrowsAsync<HubException>(() => client.Edit(new() { Edit = QueueEditEnum.Remove, ItemID = Guid.CreateVersion7() }));
    }

    [Fact]
    public async Task EditQueue_WithAnInvalidEdit_ThrowsHubException()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient client = await HubClient.Connect(factory, user.Token);
        await client.Claim(ClaimRequest(mediaFileID));

        await Assert.ThrowsAsync<HubException>(() => client.Edit(new() { Edit = QueueEditEnum.PlayNext }));
    }

    [Fact]
    public async Task RequestSnapshot_ReturnsTheQueue_OrNullWithNoSession()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient client = await HubClient.Connect(factory, user.Token);
        Assert.Null(await client.RequestSnapshot());
        QueueItem current = Item(mediaFileID);
        await client.Claim(ClaimRequest(mediaFileID, current));

        ResponseQueue? snapshot = await client.RequestSnapshot();

        Assert.Equal(current, snapshot?.Current);
    }

    [Fact]
    public async Task ACallFromAnUnregisteredConnection_IsRefused()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(user.UserID);
        await using HubClient client = await HubClient.Connect(factory, user.Token, register: false);

        await Assert.ThrowsAsync<HubException>(() => client.Claim(ClaimRequest(mediaFileID)));
        await Assert.ThrowsAsync<HubException>(() => client.Report(Report(1)));
        await Assert.ThrowsAsync<HubException>(() => client.Edit(new() { Edit = QueueEditEnum.Advance }));
        await Assert.ThrowsAsync<HubException>(() => client.RequestSnapshot());
    }

    [Fact]
    public async Task AnotherAccountsDevice_NeverReceivesTheQueueOrTheState()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount one = await api.SignUp("a@example.com");
        Guid mediaFileID = await new ApiSeeder(factory).SeedMediaFile(one.UserID);
        ApiAccount two = await api.SignUp("b@example.com");
        await using HubClient active = await HubClient.Connect(factory, one.Token);
        await using HubClient stranger = await HubClient.Connect(factory, two.Token);
        await stranger.Settle();

        await active.Claim(ClaimRequest(mediaFileID));

        Assert.True(await stranger.ReceivesNothing(Short));
        Assert.Null(await stranger.RequestSnapshot());
    }
}
