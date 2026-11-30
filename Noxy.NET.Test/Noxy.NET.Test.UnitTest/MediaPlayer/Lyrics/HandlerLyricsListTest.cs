using Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class HandlerLyricsListTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly LyricsTestStore _data;
    private readonly HandlerLyricsList _handler;

    public HandlerLyricsListTest()
    {
        _data = new(_store, UserID);
        _handler = new(new FakeUnitOfWorkFactory(_store));
    }

    [Fact]
    public async Task List_CountsSongs_AndOrdersByTitle()
    {
        EntityLyrics b = _data.AddLyrics("B");
        _data.AddLyrics("A", "[00:01.00]x");
        _data.AddSong("B", lyricsID: b.ID);
        _data.AddSong("B2", lyricsID: b.ID);

        List<ResponseLyrics> list = await _handler.Handle(new QueryLyricsList(UserID), TestContext.Current.CancellationToken);

        Assert.Equal(["A", "B"], list.Select(x => x.Title));
        Assert.Equal([0, 2], list.Select(x => x.SongCount));
        Assert.Equal([true, false], list.Select(x => x.IsTimed));
    }

    [Fact]
    public async Task List_NeverShowsAnotherUsersLyrics()
    {
        _data.AddLyrics("Mine");
        _data.AddLyrics("Theirs", userID1: Guid.CreateVersion7());

        List<ResponseLyrics> list = await _handler.Handle(new QueryLyricsList(UserID), TestContext.Current.CancellationToken);

        Assert.Equal("Mine", Assert.Single(list).Title);
    }
}
