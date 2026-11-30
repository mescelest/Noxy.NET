using Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class HandlerLyricsTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly LyricsTestStore _data;
    private readonly HandlerLyrics _handler;

    public HandlerLyricsTest()
    {
        _data = new(_store, UserID);
        _handler = new(new FakeUnitOfWorkFactory(_store));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Get_TimedLyrics_ReturnsLinesWithStartSeconds()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song", "[00:01.50]one\n[00:03.00]two");

        ResponseLyricsDetail detail = await _handler.Handle(new QueryLyrics(UserID, lyrics.ID), Token);

        Assert.True(detail.IsTimed);
        Assert.Equal([1.5, 3.0], detail.LineList.Select(x => x.StartSeconds!.Value));
        Assert.Equal(["one", "two"], detail.LineList.Select(x => x.Text));
    }

    [Fact]
    public async Task Get_PlainLyrics_ReturnsLinesWithoutStart()
    {
        EntityLyrics lyrics = _data.AddLyrics("Song", "one\ntwo");

        ResponseLyricsDetail detail = await _handler.Handle(new QueryLyrics(UserID, lyrics.ID), Token);

        Assert.False(detail.IsTimed);
        Assert.All(detail.LineList, x => Assert.Null(x.StartSeconds));
    }

    [Fact]
    public async Task Get_AnotherUsersLyrics_IsNotFound()
    {
        EntityLyrics theirs = _data.AddLyrics("Song", userID1: Guid.CreateVersion7());

        await Assert.ThrowsAsync<LyricsNotFoundException>(async () => await _handler.Handle(new QueryLyrics(UserID, theirs.ID), Token));
    }

    [Fact]
    public async Task Get_UnknownID_IsNotFound()
    {
        await Assert.ThrowsAsync<LyricsNotFoundException>(async () => await _handler.Handle(new QueryLyrics(UserID, Guid.CreateVersion7()), Token));
    }
}
