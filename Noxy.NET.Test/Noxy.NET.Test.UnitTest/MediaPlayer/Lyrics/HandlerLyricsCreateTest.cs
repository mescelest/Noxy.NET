using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class HandlerLyricsCreateTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly FakePublisher _publisher = new();
    private readonly FakeTimeProvider _time = new();
    private readonly LyricsTestStore _data;
    private readonly HandlerLyricsCreate _handler;

    public HandlerLyricsCreateTest()
    {
        _data = new(_store, UserID);
        NameKeyService serviceNameKey = new();
        _handler = new(new FakeUnitOfWorkFactory(_store), _publisher, serviceNameKey, new CreditSplittingService(serviceNameKey), _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ResponseLyrics> Create(string title = "Song", string? artist = null, string? album = null, string text = "[00:01.00]words", Guid? mediaFileID = null, bool replace = false)
    {
        return _handler.Handle(new CommandLyricsCreate(UserID, title, artist, album, text, mediaFileID, replace), Token).AsTask();
    }

    [Fact]
    public async Task Create_StoresNewLyrics_WithTheKeyOfTitleAlbumAndFirstArtist_AndTheTimedFlag()
    {
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        ResponseLyrics timed = await Create(" Song ", "Main feat. Guest", " Album ");
        await Create("Plain", text: "just words");

        Assert.Equal(2, _store.LyricsList.Count);
        EntityLyrics stored = _store.LyricsList.Single(x => x.ID == timed.ID);
        Assert.Equal(("Song", "Main feat. Guest", "Album"), (stored.Title, stored.Artist, stored.Album));
        Assert.Equal(_data.Key("Song", "Album", "Main"), stored.MatchKey);
        Assert.Equal(UserID, stored.UserID);
        Assert.True(stored.IsTimed);
        Assert.Equal(_time.Now.UtcDateTime, stored.TimeModified);
        Assert.False(_store.LyricsList.Single(x => x.Title == "Plain").IsTimed);
    }

    [Fact]
    public async Task Create_CouplesWaitingSongsWithTheSameKey()
    {
        EntityMediaFile match = _data.AddSong("Song", "Album", "Artist");
        EntityMediaFile other = _data.AddSong("Other");

        ResponseLyrics response = await Create(artist: "Artist", album: "Album");

        Assert.Equal(response.ID, match.LyricsID);
        Assert.Null(other.LyricsID);
        Assert.Equal(1, response.SongCount);
    }

    [Fact]
    public async Task Create_WithAMediaFile_CouplesThatSong_EvenWhenItsTagsDoNotMatchTheKey()
    {
        EntityMediaFile song = _data.AddSong("Another title");

        ResponseLyrics response = await Create(mediaFileID: song.ID);

        Assert.Equal(response.ID, song.LyricsID);
        Assert.Equal(1, response.SongCount);
    }

    [Fact]
    public async Task Create_WithAnExistingKey_AndNoReplace_Throws_LyricsKeyInUseException_AndChangesNothing()
    {
        EntityLyrics existing = _data.AddLyrics("Song", "mine");

        await Assert.ThrowsAsync<LyricsKeyInUseException>(() => Create("SONG", text: "theirs"));

        EntityLyrics only = Assert.Single(_store.LyricsList);
        Assert.Equal((existing.ID, "mine"), (only.ID, only.Text));
    }

    [Fact]
    public async Task Create_WithReplace_OverwritesTextAndFields_KeepingTheIDAndItsSongs()
    {
        EntityLyrics existing = _data.AddLyrics("Song", "mine");
        EntityMediaFile song = _data.AddSong("Song", lyricsID: existing.ID);

        ResponseLyrics response = await Create(" song ", text: "[00:01.00]theirs", replace: true);

        EntityLyrics only = Assert.Single(_store.LyricsList);
        Assert.Equal(existing.ID, only.ID);
        Assert.Equal(existing.ID, response.ID);
        Assert.Equal(("song", "[00:01.00]theirs", true), (only.Title, only.Text, only.IsTimed));
        Assert.Equal(existing.ID, song.LyricsID);
        Assert.Equal(1, response.SongCount);
    }

    [Fact]
    public async Task Create_WithAMediaFileOfAnotherUser_Throws_MediaNotFoundException_AndStoresNothing()
    {
        EntityMediaFile foreign = _data.AddSong("Song", userID1: Guid.CreateVersion7());

        await Assert.ThrowsAsync<MediaNotFoundException>(() => Create(mediaFileID: foreign.ID));

        Assert.Empty(_store.LyricsList);
        Assert.Null(foreign.LyricsID);
    }
}
