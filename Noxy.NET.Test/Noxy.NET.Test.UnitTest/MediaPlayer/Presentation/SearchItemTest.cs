using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SearchItemTest
{
    [Fact]
    public void Route_ArtistAlbumPlaylist_AreTheirPages()
    {
        Guid id = Guid.CreateVersion7();

        Assert.Equal($"artist/{id}", new SearchItem(SearchItemKindEnum.Artist, id, "Ann", null).Route);
        Assert.Equal($"album/{id}", new SearchItem(SearchItemKindEnum.Album, id, "Moonlight", null).Route);
        Assert.Equal($"playlist/{id}", new SearchItem(SearchItemKindEnum.Playlist, id, "Mix", null).Route);
    }

    [Fact]
    public void Route_Song_IsItsPage()
    {
        Guid id = Guid.CreateVersion7();

        Assert.Equal($"song/{id}", new SearchItem(SearchItemKindEnum.Song, id, "Moon", null).Route);
    }
}
