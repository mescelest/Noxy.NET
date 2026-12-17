using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer;

public class ArtBlobServiceTest
{
    private static readonly Guid AlbumID = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PlaylistID = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly DateTime FirstVersion = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SecondVersion = FirstVersion.AddDays(1);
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
    public async Task GetAlbumUri_NoVersion_ReturnsNullAndAsksForNoData()
    {
        string? uri = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.Null(uri);
        Assert.Empty(_art.UriRequestList);
        Assert.Empty(_store.CreateList);
    }

    [Fact]
    public async Task GetAlbumUri_Picture_ReturnsBlobUri()
    {
        _art.PictureMap[AlbumID] = PictureA;

        string? uri = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.StartsWith("blob:", uri);
        Assert.Equal($"data:image/jpeg;base64,{Convert.ToBase64String(PictureA)}", Assert.Single(_store.CreateList));
    }

    [Fact]
    public async Task GetAlbumUri_SameVersionTwice_MakesOneBlobAndReadsTheDataOnce()
    {
        _art.PictureMap[AlbumID] = PictureA;

        string? first = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        string? second = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.Equal(first, second);
        Assert.Single(_store.CreateList);
        Assert.Single(_art.UriRequestList);
    }

    [Fact]
    public async Task GetAlbumUri_ManyRowsAtOnce_MakesOneBlobAndReadsTheDataOnce()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _art.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        List<Task<string?>> callList = [.. Enumerable.Range(0, 50).Select(_ => _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small))];
        _art.Gate.SetResult();
        string?[] resultList = await Task.WhenAll(callList);

        Assert.All(resultList, x => Assert.Equal(resultList[0], x));
        Assert.Single(_store.CreateList);
        Assert.Single(_art.UriRequestList);
    }

    [Fact]
    public async Task GetAlbumUri_NewVersion_MakesNewBlobAndKeepsTheOld()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _art.VersionMap[AlbumID] = FirstVersion;
        string? first = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        _art.PictureMap[AlbumID] = PictureB;
        _art.VersionMap[AlbumID] = SecondVersion;

        string? second = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.NotEqual(first, second);
        Assert.Equal(2, _store.CreateList.Count);
        Assert.Empty(_store.RevokeList);
    }

    [Fact]
    public async Task GetAlbumUri_PictureRemoved_ReturnsNull_AndKeepsTheOldBlobUntilDispose()
    {
        _art.PictureMap[AlbumID] = PictureA;
        string? first = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        _art.VersionMap[AlbumID] = null;

        string? second = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        Assert.Null(second);
        Assert.Empty(_store.RevokeList);

        await _service.DisposeAsync();
        Assert.Equal(first, Assert.Single(_store.RevokeList));
    }

    [Fact]
    public async Task GetAlbumUri_StoreFails_ReturnsNullAndTriesAgainNextTime()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _store.FailCreate = true;

        string? failed = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        _store.FailCreate = false;
        string? retried = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.Null(failed);
        Assert.StartsWith("blob:", retried);
    }

    [Fact]
    public async Task GetAlbumUri_DataReadFails_ReturnsNullAndTriesAgainNextTime()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _art.UriFailure = new InvalidOperationException("The disk failed.");

        string? failed = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        string? retried = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.Null(failed);
        Assert.StartsWith("blob:", retried);
    }

    [Fact]
    public async Task GetAlbumUri_DisposedWhileTheBlobIsBeingMade_RevokesItAndReturnsNull()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _store.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<string?> call = _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        await _service.DisposeAsync();
        _store.Gate.SetResult();

        Assert.Null(await call);
        Assert.Equal("blob:fake/1", Assert.Single(_store.RevokeList));
    }

    [Fact]
    public async Task GetPlaylistUri_Picture_ReturnsBlobUri_AndAnAlbumWithTheSameIDIsSeparate()
    {
        _art.PlaylistUriMap[AlbumID] = "data:image/jpeg;base64,AAAA";
        _art.PictureMap[AlbumID] = PictureA;

        string? playlist = await _service.GetPlaylistUri(AlbumID, FirstVersion, ArtResolutionEnum.Small);
        string? album = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.StartsWith("blob:", playlist);
        Assert.StartsWith("blob:", album);
        Assert.NotEqual(playlist, album);
        Assert.Equal(2, _store.CreateList.Count);
    }

    [Fact]
    public async Task GetPlaylistUri_TwoVersionsOfOnePlaylist_KeepBothBlobs()
    {
        _art.PlaylistUriMap[PlaylistID] = "data:image/jpeg;base64,CCCC";

        string? older = await _service.GetPlaylistUri(PlaylistID, FirstVersion, ArtResolutionEnum.Small);
        string? newer = await _service.GetPlaylistUri(PlaylistID, SecondVersion, ArtResolutionEnum.Small);
        string? olderAgain = await _service.GetPlaylistUri(PlaylistID, FirstVersion, ArtResolutionEnum.Small);

        Assert.NotEqual(older, newer);
        Assert.Equal(older, olderAgain);
        Assert.Empty(_store.RevokeList);
        Assert.Equal(2, _art.UriRequestList.Count);
    }

    [Fact]
    public async Task DisposeAsync_RevokesEveryBlobOnce()
    {
        _art.PictureMap[AlbumID] = PictureA;
        _art.PlaylistUriMap[PlaylistID] = "data:image/jpeg;base64,BBBB";
        string? album = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        string? playlist = await _service.GetPlaylistUri(PlaylistID, FirstVersion, ArtResolutionEnum.Small);

        await _service.DisposeAsync();
        await _service.DisposeAsync();

        Assert.Equal(2, _store.RevokeList.Count);
        Assert.Contains(album, _store.RevokeList);
        Assert.Contains(playlist, _store.RevokeList);
        Assert.Null(await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small));
    }

    [Fact]
    public async Task GetAlbumUri_SmallAndFull_AreTwoBlobs_AskedForAtTheirOwnSize()
    {
        _art.PictureMap[AlbumID] = PictureA;

        string? small = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);
        string? full = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Full);
        string? smallAgain = await _service.GetAlbumUri(AlbumID, ArtResolutionEnum.Small);

        Assert.NotEqual(small, full);
        Assert.Equal(small, smallAgain);
        Assert.Equal(2, _store.CreateList.Count);
        Assert.Equal([ArtResolutionEnum.Small, ArtResolutionEnum.Full], _art.UriResolutionList);
    }
}
