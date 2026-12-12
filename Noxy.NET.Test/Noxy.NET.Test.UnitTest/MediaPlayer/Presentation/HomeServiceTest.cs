using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class HomeServiceTest
{
    private static readonly DateTime Now = new(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeMetadataStore _store = new();
    private readonly FakePlaybackControlService _control = new();
    private readonly FakePlayerService _player = new();
    private readonly FakeLocalQueueStore _queueStore = new();
    private readonly FakeRemotePlaybackService _remote = new();
    private readonly FakeQueueService _queue = new();
    private readonly HomeService _service;

    public HomeServiceTest()
    {
        _service = new(_store, _control, _player, _queueStore, _remote, _queue);
    }

    private async Task<ResponsePlaylist> AddPlaylist(string name, DateTime? played, DateTime? modified = null)
    {
        ResponsePlaylist playlist = new() { ID = Guid.CreateVersion7(), Name = name, AllowDuplicates = true, EntryCount = 0, TimeCreated = modified ?? Now, TimeModified = modified ?? Now, TimeLastPlayed = played };
        await _store.SavePlaylist(playlist);

        return playlist;
    }

    [Fact]
    public async Task Get_ReturnsAtMostSixPlayedPlaylists_NewestFirst()
    {
        for (int index = 0; index < 8; index++) await AddPlaylist($"p{index}", Now.AddMinutes(index));
        await AddPlaylist("never", null);

        HomeModel model = await _service.Get();

        Assert.Equal(["p7", "p6", "p5", "p4", "p3", "p2"], model.RecentList.Select(x => x.Name));
        Assert.True(model.HasPlaylists);
    }

    [Fact]
    public async Task Get_WhenNothingWasPlayed_ListsTheNewestPlaylistsFirst()
    {
        await AddPlaylist("old", null, Now.AddDays(-2));
        await AddPlaylist("new", null, Now.AddDays(-1));

        HomeModel model = await _service.Get();

        Assert.Equal(["new", "old"], model.RecentList.Select(x => x.Name));
    }

    [Fact]
    public async Task Get_WithNoPlaylists_HasPlaylistsIsFalse()
    {
        HomeModel model = await _service.Get();

        Assert.Empty(model.RecentList);
        Assert.False(model.HasPlaylists);
    }

    [Fact]
    public async Task Get_IncludesTheContinueInfo_AndTheTitleOfTheCurrentMediaFile()
    {
        ResponseMediaFile media = new() { ID = Guid.CreateVersion7(), Title = "Song", Artist = "Band", ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = Now, TimeModified = Now };
        await _store.SaveMediaFile(media);
        await _queueStore.Save(new(new() { QueueRevision = 1, Source = null, HistoryList = [], Current = new(Guid.CreateVersion7(), media.ID), UserQueueList = [], SourceList = [] }, 42, Now));
        _control.CanContinue = true;

        HomeModel model = await _service.Get();

        Assert.Equal(new("Song", "Band", 42, null, null), model.Continue);
    }

    [Fact]
    public async Task Get_ForAController_ShowsTheSessionsSong_WhereTheActiveDeviceStopped()
    {
        ResponseMediaFile media = new() { ID = Guid.CreateVersion7(), Title = "Remote song", Artist = "Band", ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = Now, TimeModified = Now };
        await _store.SaveMediaFile(media);
        QueueItem current = new(Guid.CreateVersion7(), media.ID);
        _queue.Queue = LiveQueue.From(new() { QueueRevision = 1, Source = null, HistoryList = [], Current = current, UserQueueList = [], SourceList = [] }, 50);
        _remote.Remote = PausedOn(current.ItemID);
        _remote.Role = PlaybackRoleEnum.Controller;
        _remote.Position = TimeSpan.FromSeconds(61);
        _control.CanContinue = true;

        HomeModel model = await _service.Get();

        Assert.Equal(new("Remote song", "Band", 61, null, null), model.Continue);
    }

    [Fact]
    public async Task Get_ForAController_WhenTheReportIsAboutAnotherSongThanTheQueues_HasNoContinue()
    {
        // When a song ends, the queue moving on and the report of the player arrive apart: the end of the old song must not be shown with the new one.
        ResponseMediaFile media = await AddMedia("Next song");
        _queue.Queue = LiveQueue.From(new() { QueueRevision = 2, Source = null, HistoryList = [], Current = new(Guid.CreateVersion7(), media.ID), UserQueueList = [], SourceList = [] }, 50);
        _remote.Remote = PausedOn(Guid.CreateVersion7());
        _remote.Role = PlaybackRoleEnum.Controller;
        _remote.Position = TimeSpan.FromSeconds(228);
        _control.CanContinue = true;

        Assert.Null((await _service.Get()).Continue);
    }

    private static RemoteState PausedOn(Guid itemID)
    {
        return new(
            new()
            {
                ActiveDeviceID = Guid.CreateVersion7(), StateRevision = 1, IsPlaying = false, PositionSeconds = 61, ServerTime = Now, Volume = 50, Shuffle = ShuffleModeEnum.Off, Repeat = RepeatModeEnum.No, CurrentItemID = itemID, Title = null, Artist = null
            }, Now);
    }

    [Fact]
    public async Task Get_WhenThePlayerHoldsTheItem_UsesItsPositionOverTheSavedOne()
    {
        // Right after a pause the saved position is still the one from before: the save follows the pause.
        ResponseMediaFile media = await AddMedia("Song");
        QueueItem current = new(Guid.CreateVersion7(), media.ID);
        await _queueStore.Save(new(new() { QueueRevision = 1, Source = null, HistoryList = [], Current = current, UserQueueList = [], SourceList = [] }, 10, Now));
        _control.CanContinue = true;
        _player.Current = current;
        _player.IsLoaded = true;
        _player.Position = TimeSpan.FromSeconds(15);

        HomeModel model = await _service.Get();

        Assert.Equal(new("Song", "Band", 15, media.AlbumID, media.Duration), model.Continue);
    }

    [Fact]
    public async Task Get_WhenThePlayerHoldsNoFile_UsesTheSavedPosition()
    {
        ResponseMediaFile media = await AddMedia("Song");
        QueueItem current = new(Guid.CreateVersion7(), media.ID);
        await _queueStore.Save(new(new() { QueueRevision = 1, Source = null, HistoryList = [], Current = current, UserQueueList = [], SourceList = [] }, 10, Now));
        _control.CanContinue = true;
        _player.Current = current;
        _player.IsLoaded = false;
        _player.Position = TimeSpan.Zero;

        HomeModel model = await _service.Get();

        Assert.Equal(new("Song", "Band", 10, media.AlbumID, media.Duration), model.Continue);
    }

    private async Task<ResponseMediaFile> AddMedia(string title)
    {
        ResponseMediaFile media = new() { ID = Guid.CreateVersion7(), Title = title, Artist = "Band", Duration = TimeSpan.FromSeconds(228), AlbumID = Guid.CreateVersion7(), ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = Now, TimeModified = Now };
        await _store.SaveMediaFile(media);

        return media;
    }

    [Fact]
    public async Task Get_WhenTheCurrentMediaFileWasDeleted_ContinuesWithTheNextOneThatStillExists_FromItsStart()
    {
        ResponseMediaFile deleted = await AddMedia("Deleted");
        ResponseMediaFile alsoDeleted = await AddMedia("Also deleted");
        ResponseMediaFile kept = await AddMedia("Kept");
        await _queueStore.Save(new(new()
        {
            QueueRevision = 1, Source = null, HistoryList = [], Current = new(Guid.CreateVersion7(), deleted.ID), UserQueueList = [new(Guid.CreateVersion7(), alsoDeleted.ID)], SourceList = [new(Guid.CreateVersion7(), kept.ID)]
        }, 42, Now));
        await _store.DeleteMediaFile(deleted.ID);
        await _store.DeleteMediaFile(alsoDeleted.ID);
        _control.CanContinue = true;

        HomeModel model = await _service.Get();

        // What plays is the next song that exists, from its start: the saved position belonged to the deleted one.
        Assert.Equal(new("Kept", "Band", 0, kept.AlbumID, kept.Duration), model.Continue);
    }

    [Fact]
    public async Task Get_WhenEveryMediaFileOfTheQueueWasDeleted_HasNoContinue()
    {
        ResponseMediaFile deleted = await AddMedia("Deleted");
        ResponseMediaFile alsoDeleted = await AddMedia("Also deleted");
        await _queueStore.Save(new(new()
        {
            QueueRevision = 1, Source = null, HistoryList = [], Current = new(Guid.CreateVersion7(), deleted.ID), UserQueueList = [], SourceList = [new(Guid.CreateVersion7(), alsoDeleted.ID)]
        }, 42, Now));
        await _store.DeleteMediaFile(deleted.ID);
        await _store.DeleteMediaFile(alsoDeleted.ID);
        _control.CanContinue = true;

        Assert.Null((await _service.Get()).Continue);
    }

    [Fact]
    public async Task Get_WhenCannotContinue_HasNoContinue()
    {
        await _queueStore.Save(new(new() { QueueRevision = 1, Source = null, HistoryList = [], Current = new(Guid.CreateVersion7(), Guid.CreateVersion7()), UserQueueList = [], SourceList = [] }, 5, Now));
        _control.CanContinue = false;

        Assert.Null((await _service.Get()).Continue);
    }

    [Fact]
    public async Task Get_WhenThereIsNoLocalCopy_HasNoContinue()
    {
        _control.CanContinue = true;

        Assert.Null((await _service.Get()).Continue);
    }

    [Fact]
    public async Task Get_NeverIncludesAPlaylistThatIsNotInTheLocalList()
    {
        ResponsePlaylist gone = await AddPlaylist("gone", Now);
        await AddPlaylist("kept", Now.AddMinutes(-1));
        await _store.DeletePlaylist(gone.ID);

        HomeModel model = await _service.Get();

        Assert.Equal(["kept"], model.RecentList.Select(x => x.Name));
    }

    [Theory]
    [InlineData(134, 228, "2:14 / 3:48")]
    [InlineData(134, null, "2:14")]
    public void ContinueInfo_TimeText_ShowsPositionAndLengthWhenKnown(int position, int? length, string expected)
    {
        TimeSpan? duration = length is { } seconds ? TimeSpan.FromSeconds(seconds) : null;

        Assert.Equal(expected, new ContinueInfo("Song", "Band", position, null, duration).TimeText);
    }

    [Fact]
    public void ItNeedsNoApiClient_ItReadsOnlyTheLocalStore()
    {
        // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
        Assert.DoesNotContain(typeof(HomeService).GetConstructors().Single().GetParameters(), x => x.ParameterType.Name.Contains("Api"));
        Assert.Equal(6, PresentationConstants.HomeRecentCount);
    }
}
