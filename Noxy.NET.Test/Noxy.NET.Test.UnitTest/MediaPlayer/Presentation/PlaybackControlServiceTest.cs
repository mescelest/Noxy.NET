using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class PlaybackControlServiceTest
{
    private readonly FakePlayerService _player = new();
    private readonly FakeQueueService _queue = new();
    private readonly FakeRemotePlaybackService _remote = new();
    private readonly FakeMediaHubService _hub = new() { IsConnected = true };
    private readonly FakePlaybackReporterService _reporter = new();
    private readonly FakeDeviceStore _storeDevice = new();
    private readonly FakeDelay _delay = new() { IsManual = true };
    private readonly FakeLogger<PlaybackControlService> _logger = new();
    private readonly PlaybackControlService _control;

    public PlaybackControlServiceTest()
    {
        _control = Create();
        _queue.Queue = LiveQueue.From(new() { QueueRevision = 1, Source = null, HistoryList = [], Current = new(Guid.NewGuid(), Guid.NewGuid()), UserQueueList = [], SourceList = [] }, 50);
        _hub.InvokeHandler = (method, _) => method == MediaHubMethodEnum.SendCommand ? CommandResultEnum.Sent : null;
    }

    private PlaybackControlService Create()
    {
        return new(_player, _queue, _remote, _hub, _reporter, new DeviceService(_storeDevice), _delay, _logger);
    }

    private void AsController()
    {
        _remote.Role = PlaybackRoleEnum.Controller;
        _remote.ActiveDeviceID = Guid.NewGuid();
        _remote.HasSession = true;
    }

    private List<RequestPlayerCommand> CommandList()
    {
        return _hub.ArgumentList(MediaHubMethodEnum.SendCommand).Cast<RequestPlayerCommand>().ToList();
    }

    private List<QueueEdit> EditList()
    {
        return _hub.ArgumentList(MediaHubMethodEnum.EditQueue).Cast<QueueEdit>().ToList();
    }

    // A call that supersedes another cancels it first, so its own wait starts a moment later: a test waits for it before it lets time pass.
    private async Task WaitForDelayCount(int count)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(10);
        while (_delay.DelayList.Count < count)
        {
            Assert.True(DateTime.UtcNow < deadline, "Timed out waiting for the waits to start.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }

    // Of a drag, every call but the last ends by being superseded (one may be cancelled before its wait even starts); the last one is the single wait left.
    private async Task WaitForTheLastWait(List<Task> dragList)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(10);
        while (!(dragList.Take(dragList.Count - 1).All(x => x.IsCompleted) && _delay.PendingCount == 1))
        {
            Assert.True(DateTime.UtcNow < deadline, "Timed out waiting for the drag to settle.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }

    private async Task RunEveryAction()
    {
        Guid id = Guid.NewGuid();
        await _control.Play();
        await _control.Pause();
        await _control.Next();
        await _control.Previous();
        await _control.SetShuffle(ShuffleModeEnum.Random);
        await _control.SetRepeat(RepeatModeEnum.Once);
        await _control.JumpTo(id, true);
        await _control.StartLibrary(id, LibrarySortEnum.Year, true, "abba");
        await _control.StartPlaylist(id, id);
        await _control.StartMetadata(QueueSourceKindEnum.Album, id, id, LibrarySortEnum.Title, false, string.Empty);
        await _control.PlayNext(id);
        await _control.AddToQueue(id);
        await _control.RemoveFromQueue(id);
        await _control.MoveInQueue(id, id);
    }

    #region -- Sessions --

    [Theory]
    [InlineData(PlaybackRoleEnum.Active, true)]
    [InlineData(PlaybackRoleEnum.Controller, false)]
    [InlineData(PlaybackRoleEnum.Local, false)]
    public async Task Join_PausesThePlayerFirst_OnlyWhenThisDeviceIsTheActiveOne(PlaybackRoleEnum role, bool pauses)
    {
        _remote.Role = role;
        Guid sessionID = Guid.CreateVersion7();

        Assert.True(await _control.JoinSession(sessionID));

        Assert.Equal(pauses, _player.CallList.Contains("Pause"));
        Assert.Equal([sessionID], _remote.JoinedList);
    }

    [Theory]
    [InlineData(PlaybackRoleEnum.Active, true)]
    [InlineData(PlaybackRoleEnum.Controller, false)]
    public async Task Leave_PausesThePlayerFirst_OnlyWhenThisDeviceIsTheActiveOne(PlaybackRoleEnum role, bool pauses)
    {
        _remote.Role = role;

        await _control.LeaveSession();

        Assert.Equal(pauses, _player.CallList.Contains("Pause"));
        Assert.Equal(1, _remote.LeaveCount);
    }

    #endregion -- Sessions --

    #region -- Routing --

    [Fact]
    public async Task AsAController_EveryCommandAndEdit_IsSentToTheServer_AndTheLocalPlayerAndQueueAreUntouched()
    {
        AsController();

        await RunEveryAction();

        Assert.Equal(
        [
            PlayerCommandEnum.Play, PlayerCommandEnum.Pause, PlayerCommandEnum.Next, PlayerCommandEnum.Previous, PlayerCommandEnum.SetShuffle, PlayerCommandEnum.SetRepeat, PlayerCommandEnum.JumpTo, PlayerCommandEnum.PlayLibrary, PlayerCommandEnum.PlayPlaylist,
            PlayerCommandEnum.PlayMetadata
        ], CommandList().Select(x => x.Command));
        Assert.Equal([QueueEditEnum.PlayNext, QueueEditEnum.AddToQueue, QueueEditEnum.Remove, QueueEditEnum.Move], EditList().Select(x => x.Edit));
        Assert.Empty(_player.CallList);
        Assert.Empty(_queue.ApplyList);
        Assert.Equal(0, _reporter.ClaimNowCount);
    }

    [Fact]
    public async Task AsAController_TheCommandsCarryTheirFields()
    {
        AsController();
        Guid id = Guid.NewGuid();
        Guid entry = Guid.NewGuid();

        await _control.SetShuffle(ShuffleModeEnum.SpreadArtists);
        await _control.SetRepeat(RepeatModeEnum.Forever);
        await _control.JumpTo(id, true);
        await _control.StartLibrary(id, LibrarySortEnum.Year, true, "abba");
        await _control.StartPlaylist(id, entry);
        await _control.StartMetadata(QueueSourceKindEnum.Artist, entry, id, LibrarySortEnum.Year, true, "abba");

        List<RequestPlayerCommand> list = CommandList();
        Assert.Equal(ShuffleModeEnum.SpreadArtists, list[0].Shuffle);
        Assert.Equal(RepeatModeEnum.Forever, list[1].Repeat);
        Assert.Equal((id, true), (list[2].ItemID, list[2].KeepSkipped));
        Assert.Equal((id, LibrarySortEnum.Year, true, "abba"), (list[3].MediaFileID, list[3].Sort, list[3].Descending, list[3].Search));
        Assert.Equal((id, entry), (list[4].PlaylistID, list[4].EntryID));
        Assert.Equal(PlayerCommandEnum.PlayMetadata, list[5].Command);
        Assert.Equal((QueueSourceKindEnum.Artist, entry, id), (list[5].SourceKind, list[5].MetadataID, list[5].MediaFileID));
        Assert.Equal((LibrarySortEnum.Year, true, "abba"), (list[5].Sort, list[5].Descending, list[5].Search));
    }

    [Fact]
    public async Task StartMetadata_WithAKindThatIsNotMetadata_Throws_AndSendsNothing_AsAController()
    {
        AsController();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _control.StartMetadata(QueueSourceKindEnum.Library, Guid.NewGuid(), Guid.NewGuid(), LibrarySortEnum.Title, false, string.Empty));

        Assert.Empty(CommandList());
        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task StartMetadata_AsActiveOrLocal_StartsItOnTheLocalPlayer()
    {
        Guid metadataID = Guid.NewGuid();
        Guid mediaFileID = Guid.NewGuid();

        await _control.StartMetadata(QueueSourceKindEnum.Genre, metadataID, mediaFileID, LibrarySortEnum.Artist, true, "x");

        Assert.Equal([$"StartMetadata Genre {metadataID} {mediaFileID} Artist True x"], _player.CallList);
        Assert.Empty(_hub.CallList);
    }

    [Fact]
    public async Task AsAController_TheQueueEditsCarryTheirFields()
    {
        AsController();
        Guid id = Guid.NewGuid();
        Guid anchor = Guid.NewGuid();

        await _control.PlayNext(id);
        await _control.MoveInQueue(id, anchor);
        await _control.RemoveFromQueue(id);

        List<QueueEdit> list = EditList();
        Assert.Equal(id, list[0].MediaFileID);
        Assert.NotEqual(Guid.Empty, list[0].ItemID);
        Assert.Equal((id, anchor), (list[1].ItemID, list[1].AfterItemID));
        Assert.Equal(id, list[2].ItemID);
    }

    [Theory]
    [InlineData(PlaybackRoleEnum.Active)]
    [InlineData(PlaybackRoleEnum.Local)]
    public async Task AsActiveOrLocal_EveryCommand_RunsLocally(PlaybackRoleEnum role)
    {
        _remote.Role = role;
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());
        _player.IsPlaying = true;

        await RunEveryAction();

        Assert.Empty(_hub.CallList);
        Assert.Equal(10, _player.CallList.Count);
        Assert.Equal([QueueEditEnum.PlayNext, QueueEditEnum.AddToQueue, QueueEditEnum.Remove, QueueEditEnum.Move], _queue.ApplyList.Select(x => x.Edit));
    }

    [Fact]
    public async Task AsActiveOrLocal_PlayResumes_AndStartsTheLoadedQueue_WhenNothingIsLoadedYet()
    {
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());
        _player.IsPlaying = false;
        _player.IsLoaded = false;

        await _control.Play();

        Assert.Equal(["Resume", "PlayCurrent"], _player.CallList);
        Assert.True(_player.IsPlaying);
    }

    [Fact]
    public async Task AsActiveOrLocal_PlayOnAPausedMedia_DoesNotStartItOver_WhenThePlayerIsNotPlayingYet()
    {
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());
        _player.IsPlaying = false;
        _player.IsLoaded = true;
        _player.ResumeIsSlow = true;

        await _control.Play();

        Assert.Equal(["Resume"], _player.CallList);
    }

    [Fact]
    public async Task ANoActiveDeviceAnswer_RunsTheActionLocally_AndThisDeviceClaimsWhenItPlays()
    {
        AsController();
        _hub.InvokeHandler = (_, _) => CommandResultEnum.NoActiveDevice;
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());

        await _control.Play();

        Assert.Single(CommandList());
        Assert.Equal(["Resume"], _player.CallList);
        Assert.Equal(1, _reporter.ClaimNowCount);
    }

    [Fact]
    public async Task ANoActiveDeviceAnswer_ForAnActionThatDoesNotPlay_DoesNotClaim()
    {
        AsController();
        _hub.InvokeHandler = (_, _) => CommandResultEnum.NoActiveDevice;

        await _control.SetShuffle(ShuffleModeEnum.Random);

        Assert.Equal(["SetShuffle Random"], _player.CallList);
        Assert.Equal(0, _reporter.ClaimNowCount);
    }

    [Fact]
    public async Task AnInvalidAnswer_DoesNothingHere_AndIsLogged()
    {
        AsController();
        _hub.InvokeHandler = (_, _) => CommandResultEnum.Invalid;

        await _control.Next();

        Assert.Empty(_player.CallList);
        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task StartPlaylist_WhileAnotherDeviceIsActive_SendsItThere_AndDoesNotPlayLocally()
    {
        AsController();
        Guid playlistID = Guid.NewGuid();

        await _control.StartPlaylist(playlistID);

        Assert.Equal(PlayerCommandEnum.PlayPlaylist, CommandList().Single().Command);
        Assert.Equal(playlistID, CommandList().Single().PlaylistID);
        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task TwoControllers_SendingAtOnce_BothReachTheServer()
    {
        AsController();
        PlaybackControlService other = Create();

        await Task.WhenAll(_control.Next(), other.Previous());

        Assert.Equal([PlayerCommandEnum.Next, PlayerCommandEnum.Previous], CommandList().Select(x => x.Command).Order());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PlayNext_AndAddToQueue_WithNothingToPlay_MakeTheSongTheCurrentOne_WithoutPlaying(bool playNext)
    {
        _queue.Queue = new();
        Guid mediaFileID = Guid.NewGuid();

        if (playNext) await _control.PlayNext(mediaFileID);
        else await _control.AddToQueue(mediaFileID);

        Assert.Equal([playNext ? QueueEditEnum.PlayNext : QueueEditEnum.AddToQueue, QueueEditEnum.Advance], _queue.ApplyList.Select(x => x.Edit));
        Assert.Equal((_queue.ApplyList[0].ItemID, mediaFileID), (_queue.ApplyList[1].Item?.ItemID, _queue.ApplyList[1].Item?.MediaFileID));
        // Saved, so that pressing play continues this queue and not an older copy.
        Assert.Equal([0d], _queue.SavedPositionList);
        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task AddToQueue_OfAController_WithNothingToPlay_OnlySendsTheAddition()
    {
        _queue.Queue = new();
        AsController();

        await _control.AddToQueue(Guid.NewGuid());

        Assert.Single(_hub.CallList);
        Assert.Empty(_queue.ApplyList);
    }

    #endregion -- Routing --

    #region -- Seek and volume --

    [Fact]
    public async Task Seek_ADragOfManySteps_SendsOneCommand_WithTheLastValue_After300ms()
    {
        AsController();
        List<Task> dragList = [];
        for (int step = 1; step <= 10; step++) dragList.Add(_control.Seek(TimeSpan.FromSeconds(step)));

        Assert.Empty(CommandList());

        await WaitForTheLastWait(dragList);
        Assert.All(_delay.DelayList, x => Assert.Equal(TimeSpan.FromMilliseconds(PresentationConstants.RemoteDeferMilliseconds), x));
        _delay.ReleaseAll();
        await Task.WhenAll(dragList);

        RequestPlayerCommand command = Assert.Single(CommandList());
        Assert.Equal(PlayerCommandEnum.Seek, command.Command);
        Assert.Equal(10, command.PositionSeconds);
        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task SetVolume_ADrag_SendsOneCommand()
    {
        AsController();
        List<Task> dragList = [];
        for (int volume = 10; volume <= 60; volume += 10) dragList.Add(_control.SetVolume(volume));

        await WaitForTheLastWait(dragList);
        _delay.ReleaseAll();
        await Task.WhenAll(dragList);

        RequestPlayerCommand command = Assert.Single(CommandList());
        Assert.Equal(PlayerCommandEnum.SetVolume, command.Command);
        Assert.Equal(60, command.Volume);
        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task PreviewVolume_ADragAsAController_SendsOneCommand_WithTheLastValue()
    {
        AsController();
        List<Task> dragList = [];
        for (int volume = 10; volume <= 60; volume += 10) dragList.Add(_control.PreviewVolume(volume));

        await WaitForTheLastWait(dragList);
        _delay.ReleaseAll();
        await Task.WhenAll(dragList);

        RequestPlayerCommand command = Assert.Single(CommandList());
        Assert.Equal(PlayerCommandEnum.SetVolume, command.Command);
        Assert.Equal(60, command.Volume);
        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task PreviewVolume_AsAController_AndTheReleaseThatFollows_SendOneCommand()
    {
        AsController();
        List<Task> dragList = [];
        for (int volume = 10; volume <= 50; volume += 10) dragList.Add(_control.PreviewVolume(volume));
        dragList.Add(_control.SetVolume(55));

        await WaitForTheLastWait(dragList);
        _delay.ReleaseAll();
        await Task.WhenAll(dragList);

        RequestPlayerCommand command = Assert.Single(CommandList());
        Assert.Equal(55, command.Volume);
    }

    [Fact]
    public async Task NotAsAController_PreviewVolume_ChangesTheLocalPlayerAtOnce_AndSavesNothing()
    {
        _remote.Role = PlaybackRoleEnum.Active;

        await _control.PreviewVolume(40);
        await _control.PreviewVolume(250);

        Assert.Equal([$"PreviewVolume {0.4}", $"PreviewVolume {1.0}"], _player.CallList);
        Assert.Empty(_delay.DelayList);
        Assert.Empty(_hub.CallList);
    }

    [Fact]
    public async Task ASeekAfterThePauseOfADrag_SendsAnother()
    {
        AsController();
        Task first = _control.Seek(TimeSpan.FromSeconds(5));
        await WaitForDelayCount(1);
        _delay.ReleaseAll();
        await first;

        Task second = _control.Seek(TimeSpan.FromSeconds(9));
        await WaitForDelayCount(2);
        _delay.ReleaseAll();
        await second;

        Assert.Equal([5.0, 9.0], CommandList().Select(x => x.PositionSeconds));
    }

    [Fact]
    public async Task ASeekAndAVolumeDrag_DoNotCancelEachOther()
    {
        AsController();
        Task seek = _control.Seek(TimeSpan.FromSeconds(5));
        Task volume = _control.SetVolume(30);

        await WaitForDelayCount(2);
        _delay.ReleaseAll();
        await Task.WhenAll(seek, volume);

        Assert.Equal([PlayerCommandEnum.Seek, PlayerCommandEnum.SetVolume], CommandList().Select(x => x.Command).Order());
    }

    [Fact]
    public async Task NotAsAController_SeekAndVolume_ChangeTheLocalPlayerAtOnce_WithNoDelay()
    {
        _remote.Role = PlaybackRoleEnum.Active;

        await _control.Seek(TimeSpan.FromSeconds(7));
        await _control.SetVolume(150);

        Assert.Equal([$"Seek {TimeSpan.FromSeconds(7)}", $"SetVolume {1.0}"], _player.CallList);
        Assert.Empty(_delay.DelayList);
        Assert.Empty(_hub.CallList);
    }

    [Fact]
    public async Task ADeferredSeek_WhenNobodyIsActive_RunsLocally()
    {
        AsController();
        _hub.InvokeHandler = (_, _) => CommandResultEnum.NoActiveDevice;
        Task seek = _control.Seek(TimeSpan.FromSeconds(12));

        await WaitForDelayCount(1);
        _delay.ReleaseAll();
        await seek;

        Assert.Equal([$"Seek {TimeSpan.FromSeconds(12)}"], _player.CallList);
    }

    #endregion -- Seek and volume --

    #region -- Transfer --

    [Fact]
    public async Task Transfer_WhileOffline_Throws_WithTheOfflineReason()
    {
        _remote.IsOnline = false;
        _remote.HasSession = true;

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => _control.Transfer(Guid.NewGuid()));

        Assert.Contains("offline", exception.Message);
        Assert.Empty(_hub.CallList);
    }

    [Fact]
    public async Task Transfer_WithoutALiveSession_Throws()
    {
        _remote.HasSession = false;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _control.Transfer(Guid.NewGuid()));

        Assert.Empty(_hub.CallList);
    }

    [Fact]
    public async Task Transfer_ToThisDevice_IsANoOp_ExceptForAControllerThatAsksForItself()
    {
        _remote.HasSession = true;
        Guid me = await new DeviceService(_storeDevice).GetDeviceID();
        _hub.InvokeHandler = (_, _) => true;

        _remote.Role = PlaybackRoleEnum.Active;
        await _control.Transfer(me);
        Assert.Empty(_hub.CallList);

        AsController();
        await _control.Transfer(me);

        Assert.Equal([me], _hub.ArgumentList(MediaHubMethodEnum.Transfer));
    }

    [Fact]
    public async Task Transfer_Sends_TheTransferMethod_WithTheTargetID()
    {
        _remote.HasSession = true;
        Guid target = Guid.NewGuid();
        _hub.InvokeHandler = (_, _) => true;

        await _control.Transfer(target);

        Assert.Equal([target], _hub.ArgumentList(MediaHubMethodEnum.Transfer));
    }

    [Fact]
    public async Task Transfer_TheServerDoesNotStart_Throws()
    {
        _remote.HasSession = true;
        _hub.InvokeHandler = (_, _) => false;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _control.Transfer(Guid.NewGuid()));
    }

    [Fact]
    public void ATransferFailedPush_IsExposed()
    {
        int failed = 0;
        _control.TransferFailed += () => failed++;

        _remote.RaiseTransferFailed();

        Assert.Equal(1, failed);
    }

    #endregion -- Transfer --

    #region -- TogglePlay --

    private void WithRemoteState(bool isPlaying)
    {
        _remote.Remote =
            new(
                new()
                {
                    ActiveDeviceID = _remote.ActiveDeviceID, StateRevision = 1, IsPlaying = isPlaying, PositionSeconds = 0, ServerTime = DateTime.UtcNow, Volume = 50, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No, CurrentItemID = null,
                    Title = null, Artist = null
                }, DateTime.UtcNow);
    }

    [Fact]
    public async Task TogglePlay_WhileTheLocalPlayerPlays_Pauses()
    {
        _player.IsPlaying = true;

        await _control.TogglePlay();

        Assert.Equal(["Pause"], _player.CallList);
    }

    [Fact]
    public async Task TogglePlay_WhileALoadedFileIsPaused_Resumes()
    {
        _player.IsPlaying = false;
        _player.IsLoaded = true;
        _queue.Queue = new();

        await _control.TogglePlay();

        Assert.Equal(["Resume"], _player.CallList);
    }

    [Fact]
    public async Task TogglePlay_AfterAPause_ResumesTheLoadedFile_AndDoesNotReloadTheQueue()
    {
        _player.IsPlaying = true;
        _player.IsLoaded = true;
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());
        _queue.LocalCopyPosition = TimeSpan.Zero;

        await _control.TogglePlay();
        await _control.TogglePlay();

        Assert.Equal(["Pause", "Resume"], _player.CallList);
        Assert.Equal(0, _queue.LoadLocalCopyCount);
        Assert.True(_player.IsPlaying);
    }

    [Fact]
    public async Task TogglePlay_WithNothingLoadedAndASavedQueue_ContinuesIt()
    {
        _player.IsLoaded = false;
        _queue.LocalCopyPosition = TimeSpan.Zero;
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());

        await _control.TogglePlay();

        Assert.Equal(1, _queue.LoadLocalCopyCount);
        Assert.Equal(["Resume", "PlayCurrent"], _player.CallList);
    }

    [Fact]
    public async Task TogglePlay_WithNothingLoadedAndNoSavedCopy_PlaysTheCurrentItem()
    {
        _player.IsLoaded = false;
        _queue.LocalCopyPosition = null;
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());

        await _control.TogglePlay();

        Assert.Contains("PlayCurrent", _player.CallList);
    }

    [Fact]
    public async Task TogglePlay_AsAControllerWhoseActiveDevicePlays_SendsPause()
    {
        AsController();
        WithRemoteState(true);
        _player.IsPlaying = false;

        await _control.TogglePlay();

        Assert.Equal([PlayerCommandEnum.Pause], CommandList().Select(x => x.Command));
        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task TogglePlay_AsAControllerWhoseActiveDeviceIsPaused_SendsPlay_EvenWhenThisDevicePlays()
    {
        AsController();
        WithRemoteState(false);
        _player.IsPlaying = true;

        await _control.TogglePlay();

        Assert.Equal([PlayerCommandEnum.Play], CommandList().Select(x => x.Command));
        Assert.Empty(_player.CallList);
    }

    #endregion -- TogglePlay --

    #region -- Continue --

    [Fact]
    public void CanContinue_WhenALocalCopyExistsAndNoDeviceIsActive()
    {
        _remote.Role = PlaybackRoleEnum.Local;

        Assert.True(_control.CanContinue);
    }

    [Fact]
    public void CanContinue_IsStillTrue_WhenASessionIsLiveButItsActiveDeviceDropped()
    {
        _remote.Role = PlaybackRoleEnum.Local;
        _remote.HasSession = true;
        _remote.ActiveDeviceID = null;

        Assert.True(_control.CanContinue);
    }

    [Fact]
    public async Task Play_WithNothingLoaded_ContinuesFromTheSavedPosition()
    {
        _remote.Role = PlaybackRoleEnum.Local;
        QueueItem item = new(Guid.NewGuid(), Guid.NewGuid());
        _queue.Queue = LiveQueue.From(new() { QueueRevision = 1, Source = null, HistoryList = [], Current = item, UserQueueList = [], SourceList = [] }, 10);
        _player.Current = item;
        _player.IsLoaded = false;
        _queue.LocalCopyPosition = TimeSpan.FromSeconds(40);

        await _control.Play();

        Assert.Equal(1, _queue.LoadLocalCopyCount);
    }

    [Fact]
    public void CanContinue_IsFalse_ForAController()
    {
        _remote.Role = PlaybackRoleEnum.Controller;

        Assert.False(_control.CanContinue);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void CanContinue_ForAController_IsWhetherTheActiveDeviceStandsStill(bool isPlaying, bool expected)
    {
        _remote.Role = PlaybackRoleEnum.Controller;
        _remote.Remote = new(new()
        {
            ActiveDeviceID = Guid.NewGuid(), StateRevision = 1, IsPlaying = isPlaying, PositionSeconds = 0, ServerTime = DateTime.UtcNow, Volume = 50, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No, CurrentItemID = null, Title = null, Artist = null
        }, DateTime.UtcNow);

        Assert.Equal(expected, _control.CanContinue);
    }

    [Fact]
    public async Task Continue_OfAController_SendsPlayToTheActiveDevice_AndLoadsNothingHere()
    {
        _remote.Role = PlaybackRoleEnum.Controller;
        _remote.Remote = new(new()
        {
            ActiveDeviceID = Guid.NewGuid(), StateRevision = 1, IsPlaying = false, PositionSeconds = 0, ServerTime = DateTime.UtcNow, Volume = 50, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No, CurrentItemID = null, Title = null, Artist = null
        }, DateTime.UtcNow);
        _hub.InvokeHandler = (_, _) => CommandResultEnum.Sent;

        Assert.True(await _control.Continue());

        Assert.Equal(PlayerCommandEnum.Play, Assert.IsType<RequestPlayerCommand>(Assert.Single(_hub.CallList).Argument).Command);
        Assert.Empty(_player.CallList);
        Assert.Equal(0, _queue.LoadLocalCopyCount);
    }

    [Fact]
    public void CanContinue_IsTrue_ForADeviceThatIsStillTheActiveOneAfterARestart_WithNothingPlaying()
    {
        _remote.Role = PlaybackRoleEnum.Active;
        _player.IsPlaying = false;

        Assert.True(_control.CanContinue);
    }

    [Fact]
    public void CanContinue_IsFalse_WhileSomethingPlays_OrThereIsNoQueue()
    {
        _player.IsPlaying = true;
        Assert.False(_control.CanContinue);

        _player.IsPlaying = false;
        _queue.Queue = new();
        Assert.False(_control.CanContinue);
    }

    [Fact]
    public async Task Continue_LoadsTheLocalCopy_AtTheSavedPosition()
    {
        _queue.LocalCopyPosition = TimeSpan.FromSeconds(73);
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());

        bool continued = await _control.Continue();

        Assert.True(continued);
        Assert.Equal(1, _queue.LoadLocalCopyCount);
        Assert.Equal(["PlayCurrent", $"Seek {TimeSpan.FromSeconds(73)}"], _player.CallList);
    }

    [Fact]
    public async Task Continue_SeeksToTheSavedPosition_EvenWhenThePlayerDoesNotReportPlayingYet()
    {
        _queue.LocalCopyPosition = TimeSpan.FromSeconds(73);
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());

        // Right after Play the real player is still opening the file and says it is not playing: the saved position must not be dropped for that.
        _player.DoesNotReportPlayingYet = true;

        await _control.Continue();

        Assert.Equal(["PlayCurrent", $"Seek {TimeSpan.FromSeconds(73)}"], _player.CallList);
    }

    [Fact]
    public async Task Continue_WhenNothingWasLoaded_DoesNotSeek()
    {
        _queue.LocalCopyPosition = TimeSpan.FromSeconds(73);
        _player.Current = null;

        await _control.Continue();

        Assert.DoesNotContain(_player.CallList, x => x.StartsWith("Seek"));
    }

    [Fact]
    public async Task Continue_WhenThePlayerSteppedOverADeletedItem_DoesNotSeekTheItemThatPlaysInstead()
    {
        _queue.LocalCopyPosition = TimeSpan.FromSeconds(73);
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());

        // The saved item has no media file any more: the player skips it, and the next item is the current one.
        _player.OnPlayCurrent = () => _queue.Queue = LiveQueue.From(new() { QueueRevision = 2, Source = null, HistoryList = [], Current = new(Guid.NewGuid(), Guid.NewGuid()), UserQueueList = [], SourceList = [] }, 50);

        await _control.Continue();

        // 73 seconds into the deleted song say nothing about the next one.
        Assert.Equal(["PlayCurrent"], _player.CallList);
    }

    [Fact]
    public async Task Continue_FromTheStartOfTheItem_DoesNotSeek()
    {
        _queue.LocalCopyPosition = TimeSpan.Zero;
        _player.Current = new(Guid.NewGuid(), Guid.NewGuid());

        await _control.Continue();

        Assert.Equal(["PlayCurrent"], _player.CallList);
    }

    [Fact]
    public async Task Continue_WithNoCopy_ReturnsFalse()
    {
        _queue.LocalCopyPosition = null;

        Assert.False(await _control.Continue());

        Assert.Empty(_player.CallList);
    }

    [Fact]
    public async Task Continue_WhenNothingCanBeContinued_DoesNothing()
    {
        _remote.Role = PlaybackRoleEnum.Controller;

        Assert.False(await _control.Continue());

        Assert.Equal(0, _queue.LoadLocalCopyCount);
    }

    #endregion -- Continue --
}
