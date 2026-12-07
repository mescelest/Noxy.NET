using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;
using Noxy.NET.MediaPlayer.Application.Notifications.Media;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class HandlerLyricsLinkSongsTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly FakePublisher _publisher = new();
    private readonly FakeTimeProvider _time = new();
    private readonly ConfigLyrics _config = new() { MaxLinkedSongs = 3 };
    private readonly LyricsTestStore _data;
    private readonly HandlerLyricsLinkSongs _handler;

    public HandlerLyricsLinkSongsTest()
    {
        _data = new(_store, UserID);
        _handler = new(new FakeUnitOfWorkFactory(_store), _publisher, Options.Create(_config), _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ResponseLyrics> Link(Guid lyricsID, params Guid[] mediaFileIDList)
    {
        return _handler.Handle(new CommandLyricsLinkSongs(UserID, lyricsID, [.. mediaFileIDList]), Token).AsTask();
    }

    [Fact]
    public async Task Link_CouplesExactlyTheList_AndAnswersTheSongCount()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        EntityMediaFile keep = _data.AddSong("Keep", lyricsID: lyrics.ID);
        EntityMediaFile drop = _data.AddSong("Drop", lyricsID: lyrics.ID);
        EntityMediaFile add = _data.AddSong("Add");

        ResponseLyrics response = await Link(lyrics.ID, keep.ID, add.ID);

        Assert.Equal(2, response.SongCount);
        Assert.Equal(lyrics.ID, keep.LyricsID);
        Assert.Equal(lyrics.ID, add.LyricsID);
        Assert.Null(drop.LyricsID);
    }

    [Fact]
    public async Task Link_BumpsOnlyTheSongsThatChanged()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        EntityMediaFile keep = _data.AddSong("Keep", lyricsID: lyrics.ID);
        EntityMediaFile add = _data.AddSong("Add");
        DateTime keepTime = keep.TimeModified;
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        await Link(lyrics.ID, keep.ID, add.ID);

        Assert.Equal(keepTime, keep.TimeModified);
        Assert.Equal(_time.Now.UtcDateTime, add.TimeModified);
    }

    // The user's other devices learn of it at once, not at their next start.
    [Fact]
    public async Task Link_TellsTheDevicesAboutTheSongsThatChanged()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        EntityMediaFile keep = _data.AddSong("Keep", lyricsID: lyrics.ID);
        EntityMediaFile drop = _data.AddSong("Drop", lyricsID: lyrics.ID);
        EntityMediaFile add = _data.AddSong("Add");
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        await Link(lyrics.ID, keep.ID, add.ID);

        List<NotificationMediaUpdated> sentList = [.. _publisher.PublishedList.OfType<NotificationMediaUpdated>()];
        Assert.Equal(new[] { drop.ID, add.ID }.Order(), sentList.Select(x => x.MediaFile.ID).Order());
        Assert.All(sentList, x => Assert.Equal(UserID, x.UserID));
        Assert.Equal(lyrics.ID, sentList.Single(x => x.MediaFile.ID == add.ID).MediaFile.LyricsID);
        Assert.Null(sentList.Single(x => x.MediaFile.ID == drop.ID).MediaFile.LyricsID);
    }

    [Fact]
    public async Task Link_MovesASongFromOtherLyrics()
    {
        EntityLyrics mine = _data.AddLyrics("Mine");
        EntityLyrics other = _data.AddLyrics("Other");
        EntityMediaFile song = _data.AddSong("Song", lyricsID: other.ID);

        await Link(mine.ID, song.ID);

        Assert.Equal(mine.ID, song.LyricsID);
    }

    [Fact]
    public async Task Link_AtTheLimit_Works()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        Guid[] idList = [.. Enumerable.Range(0, 3).Select(x => _data.AddSong($"Song {x}").ID)];

        ResponseLyrics response = await Link(lyrics.ID, idList);

        Assert.Equal(3, response.SongCount);
    }

    [Fact]
    public async Task Link_AboveTheLimit_IsRefused_NamesTheLimit_AndChangesNothing()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        List<EntityMediaFile> songList = [.. Enumerable.Range(0, 4).Select(x => _data.AddSong($"Song {x}"))];

        TooManyLinkedSongsException exception = await Assert.ThrowsAsync<TooManyLinkedSongsException>(() => Link(lyrics.ID, [.. songList.Select(x => x.ID)]));

        Assert.Equal(3, exception.Limit);
        Assert.All(songList, x => Assert.Null(x.LyricsID));
    }

    [Fact]
    public async Task Link_CountsDifferentSongsNotTheLengthOfTheList()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        EntityMediaFile song = _data.AddSong("Song");

        ResponseLyrics response = await Link(lyrics.ID, song.ID, song.ID, song.ID, song.ID);

        Assert.Equal(1, response.SongCount);
    }

    [Fact]
    public async Task Link_TheLimitComesFromTheConfiguration()
    {
        _config.MaxLinkedSongs = 1;
        EntityLyrics lyrics = _data.AddLyrics("Song");
        EntityMediaFile one = _data.AddSong("One");
        EntityMediaFile two = _data.AddSong("Two");

        await Assert.ThrowsAsync<TooManyLinkedSongsException>(() => Link(lyrics.ID, one.ID, two.ID));
    }

    [Fact]
    public async Task Link_AnotherUsersLyrics_IsNotFound()
    {
        EntityLyrics theirs = _data.AddLyrics("Song", userID1: Guid.CreateVersion7());
        EntityMediaFile song = _data.AddSong("Mine");

        await Assert.ThrowsAsync<LyricsNotFoundException>(() => Link(theirs.ID, song.ID));

        Assert.Null(song.LyricsID);
    }

    [Fact]
    public async Task Link_AnotherUsersSong_IsNotFound_AndChangesNothing()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        EntityMediaFile mine = _data.AddSong("Mine");
        EntityMediaFile theirs = _data.AddSong("Theirs", userID1: Guid.CreateVersion7());

        await Assert.ThrowsAsync<MediaNotFoundException>(() => Link(lyrics.ID, mine.ID, theirs.ID));

        Assert.Null(mine.LyricsID);
        Assert.Null(theirs.LyricsID);
    }

    [Fact]
    public async Task Limits_ReturnsTheConfiguredValue()
    {
        HandlerLyricsLimits handler = new(Options.Create(_config));

        ResponseLyricsLimits limits = await handler.Handle(new QueryLyricsLimits(UserID), Token);

        Assert.Equal(3, limits.MaxLinkedSongs);
    }
}
