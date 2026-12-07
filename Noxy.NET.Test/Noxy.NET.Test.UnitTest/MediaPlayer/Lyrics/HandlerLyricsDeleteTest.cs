using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class HandlerLyricsDeleteTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly FakePublisher _publisher = new();
    private readonly FakeTimeProvider _time = new();
    private readonly LyricsTestStore _data;
    private readonly HandlerLyricsDelete _handler;

    public HandlerLyricsDeleteTest()
    {
        _data = new(_store, UserID);
        _handler = new(new FakeUnitOfWorkFactory(_store), _publisher, _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Delete_UncouplesTheSongs_BumpsThem_AndKeepsThem()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");
        EntityMediaFile song = _data.AddSong("Song", lyricsID: lyrics.ID);
        EntityMediaFile other = _data.AddSong("Other");
        _time.Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        await _handler.Handle(new CommandLyricsDelete(UserID, [lyrics.ID]), Token);

        Assert.Empty(_store.LyricsList);
        Assert.Contains(song, _store.MediaFileList);
        Assert.Null(song.LyricsID);
        Assert.Equal(_time.Now.UtcDateTime, song.TimeModified);
        Assert.NotEqual(_time.Now.UtcDateTime, other.TimeModified);
    }

    [Fact]
    public async Task Delete_ASet_RemovesEvery_One()
    {
        EntityLyrics a = _data.AddLyrics("A");
        EntityLyrics b = _data.AddLyrics("B");
        EntityLyrics keep = _data.AddLyrics("C");

        await _handler.Handle(new CommandLyricsDelete(UserID, [a.ID, b.ID, a.ID]), Token);

        Assert.Equal(keep.ID, Assert.Single(_store.LyricsList).ID);
    }

    [Fact]
    public async Task Delete_AnUnknownID_IsNotFound_AndNothingIsDeleted()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song");

        await Assert.ThrowsAsync<LyricsNotFoundException>(async () => await _handler.Handle(new CommandLyricsDelete(UserID, [lyrics.ID, Guid.CreateVersion7()]), Token));

        Assert.Single(_store.LyricsList);
    }

    [Fact]
    public async Task Delete_AnotherUsersLyrics_IsNotFound_AndStays()
    {
        EntityLyrics theirs = _data.AddLyrics("Song", userID1: Guid.CreateVersion7());

        await Assert.ThrowsAsync<LyricsNotFoundException>(async () => await _handler.Handle(new CommandLyricsDelete(UserID, [theirs.ID]), Token));

        Assert.Single(_store.LyricsList);
    }
}
