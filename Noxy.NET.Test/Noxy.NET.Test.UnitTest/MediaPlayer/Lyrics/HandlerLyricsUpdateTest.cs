using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class HandlerLyricsUpdateTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly FakePublisher _publisher = new();
    private readonly FakeTimeProvider _time = new();
    private readonly LyricsTestStore _data;
    private readonly HandlerLyricsUpdate _handler;

    public HandlerLyricsUpdateTest()
    {
        _data = new(_store, UserID);
        NameKeyService serviceNameKey = new();
        _handler = new(new FakeUnitOfWorkFactory(_store), _publisher, serviceNameKey, new CreditSplittingService(serviceNameKey), _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ResponseLyrics> Update(Guid id, string title = "Song", string? artist = null, string? album = null, string text = "[00:01.00]words", bool replaceExisting = false)
    {
        return _handler.Handle(new CommandLyricsUpdate(UserID, id, title, artist, album, text, replaceExisting), Token).AsTask();
    }

    [Fact]
    public async Task Update_StoresTextAndFields_SetsTheTimedFlag_AndRecomputesTheKey()
    {
        EntityLyrics lyrics = _data.AddLyrics("Old", "plain words");
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        ResponseLyrics response = await Update(lyrics.ID, " New Title ", "Main feat. Guest", " Album ", "[00:02.00]x\n[00:03.00]y");

        EntityLyrics stored = Assert.Single(_store.LyricsList);
        Assert.Equal(("New Title", "Main feat. Guest", "Album"), (stored.Title, stored.Artist, stored.Album));
        Assert.Equal("[00:02.00]x\n[00:03.00]y", stored.Text);
        Assert.True(stored.IsTimed);
        Assert.Equal(_data.Key("New Title", "Album", "Main"), stored.MatchKey);
        Assert.Equal(_time.Now.UtcDateTime, stored.TimeModified);
        Assert.Equal((lyrics.ID, "New Title", true), (response.ID, response.Title, response.IsTimed));
    }

    [Fact]
    public async Task Update_BlankArtistAndAlbum_AreStoredAsNone()
    {
        EntityLyrics lyrics = _data.AddLyrics("Old", "x", "Album", "Artist");

        await Update(lyrics.ID, "Song", "  ", "");

        EntityLyrics stored = Assert.Single(_store.LyricsList);
        Assert.Null(stored.Artist);
        Assert.Null(stored.Album);
        Assert.Equal(_data.Key("Song"), stored.MatchKey);
    }

    [Fact]
    public async Task Update_PlainText_IsNotTimed_AndEmptyTextIsAllowed()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song", "[00:01.00]x");

        await Update(lyrics.ID, text: "just words");
        Assert.False(Assert.Single(_store.LyricsList).IsTimed);

        await Update(lyrics.ID, text: "");
        Assert.Equal(string.Empty, Assert.Single(_store.LyricsList).Text);
    }

    [Fact]
    public async Task Update_KeepsTheCouplings_AndDoesNotBumpTheSongs()
    {
        EntityLyrics lyrics = _data.AddLyrics("Old");
        EntityMediaFile song = _data.AddSong("Old", lyricsID: lyrics.ID);
        DateTime songTime = song.TimeModified;

        ResponseLyrics response = await Update(lyrics.ID, "A new title");

        Assert.Equal(lyrics.ID, song.LyricsID);
        Assert.Equal(songTime, song.TimeModified);
        Assert.Equal(1, response.SongCount);
    }

    [Fact]
    public async Task Update_ATitleThatMatchesOtherLyrics_IsRefused_AndChangesNothing()
    {
        EntityLyrics lyrics = _data.AddLyrics("Mine", "mine");
        _data.AddLyrics("Taken", "theirs");

        await Assert.ThrowsAsync<LyricsKeyInUseException>(() => Update(lyrics.ID, "  TAKEN "));

        Assert.Equal(2, _store.LyricsList.Count);
        Assert.Equal(("Mine", "mine"), (_store.LyricsList.Single(x => x.ID == lyrics.ID).Title, _store.LyricsList.Single(x => x.ID == lyrics.ID).Text));
    }

    [Fact]
    public async Task Update_ToItsOwnKey_IsNotAConflict()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song", "old");

        await Update(lyrics.ID, "SONG", text: "new");

        Assert.Equal("new", Assert.Single(_store.LyricsList).Text);
    }

    [Fact]
    public async Task Update_WithReplaceExisting_MovesTheOthersSongsHere_BumpsThem_DeletesTheOther_AndKeepsThisID()
    {
        EntityLyrics mine = _data.AddLyrics("Mine");
        EntityLyrics other = _data.AddLyrics("Taken");
        EntityMediaFile otherSong = _data.AddSong("Taken", lyricsID: other.ID);
        EntityMediaFile mySong = _data.AddSong("Mine", lyricsID: mine.ID);
        DateTime mySongTime = mySong.TimeModified;
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        int commitsBefore = _store.CommitCount;

        ResponseLyrics response = await Update(mine.ID, "Taken", replaceExisting: true);

        Assert.Equal(mine.ID, Assert.Single(_store.LyricsList).ID);
        Assert.Equal(mine.ID, otherSong.LyricsID);
        Assert.Equal(_time.Now.UtcDateTime, otherSong.TimeModified);
        Assert.Equal(mine.ID, mySong.LyricsID);
        Assert.Equal(mySongTime, mySong.TimeModified);
        Assert.Equal(2, response.SongCount);
        Assert.Equal(commitsBefore + 1, _store.CommitCount);
    }

    [Fact]
    public async Task Update_WithReplaceExisting_AndNoConflict_JustSaves()
    {
        EntityLyrics lyrics = _data.AddLyrics("Mine");
        _data.AddLyrics("Elsewhere");

        await Update(lyrics.ID, "Renamed", replaceExisting: true);

        Assert.Equal(2, _store.LyricsList.Count);
        Assert.Equal("Renamed", _store.LyricsList.Single(x => x.ID == lyrics.ID).Title);
    }

    [Fact]
    public async Task Update_NeverReachesAnotherUsersLyrics()
    {
        EntityLyrics theirs = _data.AddLyrics("Song", userID1: Guid.CreateVersion7());

        await Assert.ThrowsAsync<LyricsNotFoundException>(() => Update(theirs.ID, "Hacked"));

        Assert.Equal("Song", Assert.Single(_store.LyricsList).Title);
    }

    [Fact]
    public async Task Update_ATakenKeyOfAnotherUser_IsNoConflict()
    {
        EntityLyrics mine = _data.AddLyrics("Mine");
        _data.AddLyrics("Theirs", userID1: Guid.CreateVersion7());

        await Update(mine.ID, "Theirs");

        Assert.Equal("Theirs", _store.LyricsList.Single(x => x.ID == mine.ID).Title);
    }

    [Fact]
    public async Task Update_LosingAKeyRace_IsRunAgainAndThenSucceeds()
    {
        EntityLyrics lyrics = _data.AddLyrics("Old");
        _store.KeyConflictCommitCount = 1;

        await Update(lyrics.ID, "New");

        Assert.Equal("New", Assert.Single(_store.LyricsList).Title);
    }

    [Fact]
    public async Task Source_ReturnsTheStoredTextAndFields()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song", "[00:01.00]hello", "Album", "Artist");
        HandlerLyricsSource handler = new(new FakeUnitOfWorkFactory(_store));

        ResponseLyricsSource source = await handler.Handle(new QueryLyricsSource(UserID, lyrics.ID), Token);

        Assert.Equal((lyrics.ID, "Song", "Artist", "Album", true, "[00:01.00]hello"), (source.ID, source.Title, source.Artist, source.Album, source.IsTimed, source.Text));
    }

    [Fact]
    public async Task Source_AnotherUsersLyrics_IsNotFound()
    {
        EntityLyrics theirs = _data.AddLyrics("Song", userID1: Guid.CreateVersion7());
        HandlerLyricsSource handler = new(new FakeUnitOfWorkFactory(_store));

        await Assert.ThrowsAsync<LyricsNotFoundException>(async () => await handler.Handle(new QueryLyricsSource(UserID, theirs.ID), Token));
    }
}
