using Noxy.NET.MediaPlayer.Application.Handlers.Media;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Media;

public class HandlerMediaPlaylistListTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly FakeStore _store = new();
    private readonly HandlerMediaPlaylistList _handler;

    public HandlerMediaPlaylistListTest()
    {
        _handler = new(new FakeUnitOfWorkFactory(_store));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Guid MediaFile(Guid userID)
    {
        EntityMediaFile file = new()
        {
            FilePath = $"{Guid.CreateVersion7()}.mp3",
            ContentType = "audio/mpeg",
            SizeBytes = 3,
            ContentHash = new('a', 64),
            UserID = userID
        };

        _store.MediaFileList.Add(file);
        return file.ID;
    }

    private void Playlist(Guid userID, string name, params Guid[] mediaFileIDList)
    {
        DateTime now = DateTime.UtcNow;
        EntityPlaylist playlist = new() { UserID = userID, Name = name, TimeCreated = now, TimeModified = now };
        foreach (Guid mediaFileID in mediaFileIDList) playlist.EntryList.Add(new() { PlaylistID = playlist.ID, MediaFileID = mediaFileID, Position = playlist.EntryList.Count });

        _store.PlaylistList.Add(playlist);
    }

    private Task<List<ResponsePlaylist>> Handle(Guid id, Guid? userID = null)
    {
        return _handler.Handle(new(userID ?? UserID, id), Token).AsTask();
    }

    [Fact]
    public async Task ReturnsOnlyThePlaylistsOfTheUserThatContainTheSong_WithTheirFullEntryCount()
    {
        Guid song = MediaFile(UserID);
        Guid other = MediaFile(UserID);
        Playlist(UserID, "Has it", song, other);
        Playlist(UserID, "Does not", other);
        Playlist(Guid.CreateVersion7(), "Someone else's", song);

        List<ResponsePlaylist> list = await Handle(song);

        ResponsePlaylist only = Assert.Single(list);
        Assert.Equal("Has it", only.Name);
        Assert.Equal(2, only.EntryCount);
    }

    [Fact]
    public async Task ReturnsEmpty_WhenNoPlaylistHoldsIt()
    {
        Guid song = MediaFile(UserID);
        Playlist(UserID, "Other", MediaFile(UserID));

        Assert.Empty(await Handle(song));
    }

    [Fact]
    public async Task Throws_ForAnUnknownSong()
    {
        await Assert.ThrowsAsync<MediaNotFoundException>(() => Handle(Guid.CreateVersion7()));
    }

    [Fact]
    public async Task Throws_ForAnotherUsersSong()
    {
        Guid song = MediaFile(Guid.CreateVersion7());

        await Assert.ThrowsAsync<MediaNotFoundException>(() => Handle(song));
    }
}
