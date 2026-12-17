using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer;

public class ArtBlobServiceTest
{
    private static readonly Guid AlbumID = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly byte[] PictureA = [1, 2, 3];
    private static readonly byte[] PictureB = [4, 5, 6];

    private readonly FakeArtService _art = new();
    private readonly FakeBlobUriStore _store = new();
    private readonly ArtBlobService _service;

    public ArtBlobServiceTest()
    {
        _service = new(_art, _store);
    }

    [Fact]
    public async Task GetAlbumUri_NoPicture_ReturnsNullAndMakesNoBlob()
    {
        string? uri = await _service.GetAlbumUri(AlbumID);

        Assert.Null(uri);
        Assert.Empty(_store.CreateList);
    }

    [Fact]
    public async Task GetAlbumUri_Picture_ReturnsBlobUri()
    {
        _art.PictureMap[AlbumID] = PictureA;

        string? uri = await _service.GetAlbumUri(AlbumID);

        Assert.StartsWith("blob:", uri);
        Assert.Equal($"data:image/jpeg;base64,{Convert.ToBase64String(PictureA)}", Assert.Single(_store.CreateList));
    }

    [Fact]
    public async Task GetAlbumUri_SamePictureTwice_MakesOneBlob()
    {
        _art.PictureMap[AlbumID] = PictureA;

        string? first = await _service.GetAlbumUri(AlbumID);
        string? second = await _service.GetAlbumUri(AlbumID);

        Assert.Equal(first, second);
        Assert.Single(_store.CreateList);
    }

    [Fact]
    public async Task GetAlbumUri_ManyRowsAtOnce_MakesOneBlob()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _art.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        List<Task<string?>> callList = [.. Enumerable.Range(0, 50).Select(_ => _service.GetAlbumUri(AlbumID))];
        _art.Gate.SetResult();
        string?[] resultList = await Task.WhenAll(callList);

        Assert.All(resultList, x => Assert.Equal(resultList[0], x));
        Assert.Single(_store.CreateList);
    }

    [Fact]
    public async Task GetAlbumUri_PictureChanged_MakesNewBlobThenRevokesOld()
    {
        _art.PictureMap[AlbumID] = PictureA;
        string? first = await _service.GetAlbumUri(AlbumID);
        _art.PictureMap[AlbumID] = PictureB;

        string? second = await _service.GetAlbumUri(AlbumID);

        Assert.NotEqual(first, second);
        Assert.Equal(first, Assert.Single(_store.RevokeList));
        Assert.Equal(["create", "create", "revoke"], _store.CallList);
    }

    [Fact]
    public async Task GetAlbumUri_PictureChangesWhileBlobIsBeingMade_LaterCallGetsTheNewPicture()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _store.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<string?> first = _service.GetAlbumUri(AlbumID);
        _art.PictureMap[AlbumID] = PictureB;
        Task<string?> second = _service.GetAlbumUri(AlbumID);

        _store.Gate.SetResult();
        await first;

        Assert.Equal("blob:fake/2", await second);
        Assert.Equal("blob:fake/2", await _service.GetAlbumUri(AlbumID));
        Assert.Equal(2, _store.CreateList.Count);
        Assert.Equal("blob:fake/1", Assert.Single(_store.RevokeList));
    }

    [Fact]
    public async Task GetPlaylistUri_TwoVersionsOfOnePlaylist_KeepBothBlobs()
    {
        Guid playlistID = Guid.Parse("33333333-3333-3333-3333-333333333333");
        _art.PlaylistUriMap[playlistID] = "data:image/jpeg;base64,CCCC";

        string? older = await _service.GetPlaylistUri(playlistID, DateTime.UnixEpoch);
        string? newer = await _service.GetPlaylistUri(playlistID, DateTime.UnixEpoch.AddDays(1));
        string? olderAgain = await _service.GetPlaylistUri(playlistID, DateTime.UnixEpoch);

        Assert.NotEqual(older, newer);
        Assert.Equal(older, olderAgain);
        Assert.Empty(_store.RevokeList);
    }

    [Fact]
    public async Task GetAlbumUri_PictureRemoved_RevokesOldAndReturnsNull()
    {
        _art.PictureMap[AlbumID] = PictureA;
        string? first = await _service.GetAlbumUri(AlbumID);
        _art.PictureMap[AlbumID] = null;

        string? second = await _service.GetAlbumUri(AlbumID);

        Assert.Null(second);
        Assert.Equal(first, Assert.Single(_store.RevokeList));
    }

    [Fact]
    public async Task GetAlbumUri_StoreFails_ReturnsNullAndTriesAgainNextTime()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _store.FailCreate = true;

        string? failed = await _service.GetAlbumUri(AlbumID);
        _store.FailCreate = false;
        string? retried = await _service.GetAlbumUri(AlbumID);

        Assert.Null(failed);
        Assert.StartsWith("blob:", retried);
    }

    [Fact]
    public async Task GetPlaylistUri_Picture_ReturnsBlobUri_AndAnAlbumWithTheSameIDIsSeparate()
    {
        _art.PlaylistUriMap[AlbumID] = "data:image/jpeg;base64,AAAA";
        _art.PictureMap[AlbumID] = PictureA;

        string? playlist = await _service.GetPlaylistUri(AlbumID, DateTime.UnixEpoch);
        string? album = await _service.GetAlbumUri(AlbumID);

        Assert.StartsWith("blob:", playlist);
        Assert.StartsWith("blob:", album);
        Assert.NotEqual(playlist, album);
        Assert.Equal(2, _store.CreateList.Count);
    }

    [Fact]
    public async Task DisposeAsync_RevokesEveryBlobOnce()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _art.PlaylistUriMap[Guid.Parse("22222222-2222-2222-2222-222222222222")] = "data:image/jpeg;base64,BBBB";
        string? album = await _service.GetAlbumUri(AlbumID);
        string? playlist = await _service.GetPlaylistUri(Guid.Parse("22222222-2222-2222-2222-222222222222"), DateTime.UnixEpoch);

        await _service.DisposeAsync();
        await _service.DisposeAsync();

        Assert.Equal(2, _store.RevokeList.Count);
        Assert.Contains(album, _store.RevokeList);
        Assert.Contains(playlist, _store.RevokeList);
        Assert.Null(await _service.GetAlbumUri(AlbumID));
    }
}
