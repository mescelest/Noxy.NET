using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SearchActionServiceTest
{
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakePlaybackControlService _control = new();
    private readonly FakeState<FeatureLibraryState> _library = new(new());
    private readonly SearchActionService _service;

    public SearchActionServiceTest()
    {
        _service = new(_control, _library);
    }

    private static ResponseMediaFile Song(string title, Guid? artistID = null, Guid? albumID = null)
    {
        return new() { ID = Guid.CreateVersion7(), Title = title, ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = Now, TimeModified = Now, ArtistIDList = artistID is null ? [] : [artistID.Value], AlbumID = albumID };
    }

    [Fact]
    public async Task Play_Song_StartsLibraryAtSong()
    {
        Guid id = Guid.CreateVersion7();

        bool done = await _service.Perform(new(SearchItemKindEnum.Song, id, "Moon", null), SearchActionEnum.Play);

        Assert.True(done);
        Assert.Equal([$"StartLibrary {id} Title False "], _control.CallList);
    }

    [Fact]
    public async Task Play_Artist_StartsMetadataAtFirstSongOfArtist()
    {
        Guid artistID = Guid.CreateVersion7();
        ResponseMediaFile first = Song("Apple", artistID);
        _library.Value = new() { MediaList = [Song("Zebra", artistID), first, Song("Aardvark")] };

        bool done = await _service.Perform(new(SearchItemKindEnum.Artist, artistID, "Ann", null), SearchActionEnum.Play);

        Assert.True(done);
        Assert.Equal([$"StartMetadata Artist {artistID} {first.ID} Title False "], _control.CallList);
    }

    [Fact]
    public async Task Play_Album_StartsMetadataAtFirstSongOfAlbum()
    {
        Guid albumID = Guid.CreateVersion7();
        ResponseMediaFile first = Song("Apple", albumID: albumID);
        _library.Value = new() { MediaList = [Song("Zebra", albumID: albumID), first, Song("Other")] };

        bool done = await _service.Perform(new(SearchItemKindEnum.Album, albumID, "Moonlight", null), SearchActionEnum.Play);

        Assert.True(done);
        Assert.Equal([$"StartMetadata Album {albumID} {first.ID} Title False "], _control.CallList);
    }

    [Fact]
    public async Task Play_ArtistWithNoSongs_ReturnsFalseAndStartsNothing()
    {
        _library.Value = new() { MediaList = [Song("Other")] };

        bool done = await _service.Perform(new(SearchItemKindEnum.Artist, Guid.CreateVersion7(), "Ann", null), SearchActionEnum.Play);

        Assert.False(done);
        Assert.Empty(_control.CallList);
    }

    [Fact]
    public async Task Play_AlbumWithNoSongs_ReturnsFalseAndStartsNothing()
    {
        bool done = await _service.Perform(new(SearchItemKindEnum.Album, Guid.CreateVersion7(), "Moonlight", null), SearchActionEnum.Play);

        Assert.False(done);
        Assert.Empty(_control.CallList);
    }

    [Fact]
    public async Task Play_Playlist_StartsPlaylist()
    {
        Guid id = Guid.CreateVersion7();

        bool done = await _service.Perform(new(SearchItemKindEnum.Playlist, id, "Mix", null), SearchActionEnum.Play);

        Assert.True(done);
        Assert.Equal([$"StartPlaylist {id} "], _control.CallList);
    }

    [Fact]
    public async Task Queue_Song_AddsToQueue()
    {
        Guid id = Guid.CreateVersion7();

        bool done = await _service.Perform(new(SearchItemKindEnum.Song, id, "Moon", null), SearchActionEnum.Queue);

        Assert.True(done);
        Assert.Equal([$"AddToQueue {id}"], _control.CallList);
    }

    [Fact]
    public async Task Queue_Album_ReturnsFalse()
    {
        bool done = await _service.Perform(new(SearchItemKindEnum.Album, Guid.CreateVersion7(), "Moonlight", null), SearchActionEnum.Queue);

        Assert.False(done);
        Assert.Empty(_control.CallList);
    }

    [Theory]
    [InlineData(SearchItemKindEnum.Song)]
    [InlineData(SearchItemKindEnum.Artist)]
    [InlineData(SearchItemKindEnum.Album)]
    [InlineData(SearchItemKindEnum.Playlist)]
    public async Task Open_ReturnsTrueAndPlaysNothing(SearchItemKindEnum kind)
    {
        bool done = await _service.Perform(new(kind, Guid.CreateVersion7(), "Moon", null), SearchActionEnum.Open);

        Assert.True(done);
        Assert.Empty(_control.CallList);
    }
}
