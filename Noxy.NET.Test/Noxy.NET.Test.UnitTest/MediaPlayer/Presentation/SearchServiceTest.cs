using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Features.MetadataList;
using Noxy.NET.MediaPlayer.Presentation.Features.PlaylistList;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SearchServiceTest
{
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeState<FeatureLibraryState> _library = new(new());
    private readonly FakeState<FeatureMetadataListState> _metadata = new(new());
    private readonly FakeState<FeaturePlaylistListState> _playlist = new(new());
    private readonly SearchService _service;

    public SearchServiceTest()
    {
        _service = new(_library, _metadata, _playlist);
    }

    private static ResponseMediaFile Song(string title, string? artist = null)
    {
        return new() { ID = Guid.CreateVersion7(), Title = title, Artist = artist, ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = Now, TimeModified = Now };
    }

    private static ResponseArtist Artist(string name)
    {
        return new() { ID = Guid.CreateVersion7(), Name = name, MediaFileCount = 1, TimeModified = Now };
    }

    private static ResponseAlbum Album(string title, params Guid[] artistIDList)
    {
        return new() { ID = Guid.CreateVersion7(), Title = title, ArtistIDList = [.. artistIDList], MediaFileCount = 1, TimeModified = Now };
    }

    private static ResponsePlaylist Playlist(string name)
    {
        return new() { ID = Guid.CreateVersion7(), Name = name, AllowDuplicates = true, EntryCount = 0, TimeCreated = Now, TimeModified = Now, TimeLastPlayed = null };
    }

    [Fact]
    public void Search_Blank_ReturnsEmpty()
    {
        _library.Value = new() { MediaList = [Song("Moon")] };

        Assert.True(_service.Search("  ", null).IsEmpty);
        Assert.True(_service.Search(null, null).IsEmpty);
    }

    [Fact]
    public void Search_GroupsEachKind()
    {
        ResponseMediaFile song = Song("Moon River");
        _library.Value = new() { MediaList = [song, Song("Other")] };
        _metadata.Value = new() { ArtistList = [Artist("Moon Unit")], AlbumList = [Album("Moonlight")] };
        _playlist.Value = new() { PlaylistList = [Playlist("Late moon")] };

        SearchResult result = _service.Search("moon", null);

        Assert.Equal([new SearchItem(SearchItemKindEnum.Song, song.ID, "Moon River", null)], result.SongList);
        Assert.Equal(SearchItemKindEnum.Artist, Assert.Single(result.ArtistList).Kind);
        Assert.Equal(SearchItemKindEnum.Album, Assert.Single(result.AlbumList).Kind);
        Assert.Equal(SearchItemKindEnum.Playlist, Assert.Single(result.PlaylistList).Kind);
        Assert.Equal([SearchItemKindEnum.Song, SearchItemKindEnum.Artist, SearchItemKindEnum.Album, SearchItemKindEnum.Playlist], result.All.Select(x => x.Kind));
    }

    [Fact]
    public void Search_StartsWithRanksAboveContains()
    {
        _library.Value = new() { MediaList = [Song("Blue Moon"), Song("Moonlight")] };

        SearchResult result = _service.Search("moon", null);

        Assert.Equal(["Moonlight", "Blue Moon"], result.SongList.Select(x => x.Name));
    }

    [Fact]
    public void Search_SameRank_SortsByName()
    {
        _library.Value = new() { MediaList = [Song("Moon b"), Song("moon A"), Song("Moon c")] };

        Assert.Equal(["moon A", "Moon b", "Moon c"], _service.Search("moon", null).SongList.Select(x => x.Name));
    }

    [Fact]
    public void Search_Limit_CutsEachGroup()
    {
        _library.Value = new() { MediaList = [Song("Moon 1"), Song("Moon 2"), Song("Moon 3")] };

        Assert.Equal(2, _service.Search("moon", 2).SongList.Count);
    }

    [Fact]
    public void Search_NoLimit_ReturnsAll()
    {
        _library.Value = new() { MediaList = [Song("Moon 1"), Song("Moon 2"), Song("Moon 3")] };

        Assert.Equal(3, _service.Search("moon", null).SongList.Count);
    }

    [Fact]
    public void Search_SongDetail_IsArtist()
    {
        _library.Value = new() { MediaList = [Song("Blue Moon", "Sinatra")] };

        Assert.Equal("Sinatra", Assert.Single(_service.Search("moon", null).SongList).Detail);
        Assert.Single(_service.Search("sinatra", null).SongList);
    }

    [Fact]
    public void Search_AlbumDetail_IsArtistNames()
    {
        ResponseArtist first = Artist("Ann");
        ResponseArtist second = Artist("Bob");
        _metadata.Value = new() { ArtistList = [first, second], AlbumList = [Album("Moonlight", first.ID, second.ID)] };

        Assert.Equal("Ann & Bob", Assert.Single(_service.Search("moon", null).AlbumList).Detail);
    }

    [Fact]
    public void Search_ReadsCurrentState_OnEachCall()
    {
        Assert.True(_service.Search("moon", null).IsEmpty);

        _library.Value = new() { MediaList = [Song("Moon")] };

        Assert.Single(_service.Search("moon", null).SongList);
    }
}
