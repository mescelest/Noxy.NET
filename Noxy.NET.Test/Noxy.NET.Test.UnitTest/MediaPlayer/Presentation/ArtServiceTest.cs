using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ArtServiceTest
{
    private static readonly DateTime FirstVersion = new(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);
    private static readonly byte[] Bytes = [0xFF, 0xD8, 1, 2, 3];
    private const string Prefix = "data:image/jpeg;base64,";

    private readonly FakeApiClient _api = new();
    private readonly FakeArtCacheStore _cache = new();
    private readonly FakeMetadataStore _store = new();
    private readonly FakeMetadataSyncService _sync = new();
    private readonly ArtService _service;

    public ArtServiceTest()
    {
        _api.AlbumArtHandler = _ => Bytes;
        _service = new(_api, _cache, _store, _sync);
    }

    private static string Uri(byte[] bytes)
    {
        return Prefix + Convert.ToBase64String(bytes);
    }

    private async Task<ResponseAlbum> SeedAlbum(DateTime? timeArtModified)
    {
        ResponseAlbum album = new() { ID = Guid.CreateVersion7(), Title = "A", ArtistIDList = [], MediaFileCount = 1, TimeModified = FirstVersion, TimeArtModified = timeArtModified };
        await _store.Album.Save(album);
        return album;
    }

    private async Task SetArtTime(ResponseAlbum album, DateTime? timeArtModified)
    {
        await _store.Album.Save(new() { ID = album.ID, Title = album.Title, ArtistIDList = [], MediaFileCount = 1, TimeModified = FirstVersion, TimeArtModified = timeArtModified });
    }

    [Fact]
    public async Task GetAlbumArt_ReturnsTheBytesOfThePicture()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);

        Assert.Equal(Bytes, await _service.GetAlbumArt(album.ID));
    }

    [Fact]
    public async Task GetAlbumArt_AnAlbumWithNoPicture_IsNull_AndMakesNoRequest()
    {
        ResponseAlbum album = await SeedAlbum(null);

        Assert.Null(await _service.GetAlbumArt(album.ID));

        Assert.Empty(_api.AlbumArtRequestList);
    }

    [Fact]
    public async Task GetAlbumArt_WhenTheServerCannotGiveIt_IsNull()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        _api.AlbumArtHandler = _ => throw new HttpRequestException("down");

        Assert.Null(await _service.GetAlbumArt(album.ID));
    }

    [Fact]
    public async Task GetAlbumArtUri_AnAlbumWithNoArtTime_IsNull_AndMakesNoRequest()
    {
        ResponseAlbum album = await SeedAlbum(null);

        Assert.Null(await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full));

        Assert.Empty(_api.AlbumArtRequestList);
        Assert.Equal(0, _cache.SaveCount);
    }

    [Fact]
    public async Task GetAlbumArtUri_AnUnknownAlbum_IsNull_AndMakesNoRequest()
    {
        Assert.Null(await _service.GetAlbumArtUri(Guid.CreateVersion7(), ArtResolutionEnum.Full));

        Assert.Empty(_api.AlbumArtRequestList);
    }

    [Fact]
    public async Task GetAlbumArtUri_TheFirstCall_FetchesSavesAndReturnsTheDataUri()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);

        string? uri = await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        Assert.Equal(Uri(Bytes), uri);
        Assert.Equal([album.ID], _api.AlbumArtRequestList);
        Assert.Equal((FirstVersion, Bytes), _cache.CopyList[album.ID]);
    }

    [Fact]
    public async Task GetAlbumArtUri_ASecondCallOfTheSameVersion_MakesNoRequest()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        string? uri = await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        Assert.Equal(Uri(Bytes), uri);
        Assert.Single(_api.AlbumArtRequestList);
    }

    [Fact]
    public async Task GetAlbumArtUri_ACopyOnTheDevice_IsReadWithoutARequest_ByAFreshService()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        ArtService restarted = new(_api, _cache, _store, _sync);

        string? uri = await restarted.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        Assert.Equal(Uri(Bytes), uri);
        Assert.Single(_api.AlbumArtRequestList);
    }

    [Fact]
    public async Task GetAlbumArtUri_ANewerVersion_FetchesAgain_AndReplacesTheCopy()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        byte[] newer = [0xFF, 0xD8, 9, 9];
        _api.AlbumArtHandler = _ => newer;
        DateTime second = FirstVersion.AddHours(1);
        await SetArtTime(album, second);

        string? uri = await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        Assert.Equal(Uri(newer), uri);
        Assert.Equal(2, _api.AlbumArtRequestList.Count);
        Assert.Equal((second, newer), _cache.CopyList[album.ID]);
    }

    [Fact]
    public async Task GetAlbumArtUri_A404_IsNull_KeepsTheOldCopy_AndIsNotAskedAgainForThatVersion()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        DateTime second = FirstVersion.AddHours(1);
        await SetArtTime(album, second);
        _api.AlbumArtHandler = _ => null;

        string? first = await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        string? again = await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        Assert.Null(first);
        Assert.Null(again);
        Assert.Equal(2, _api.AlbumArtRequestList.Count);
        Assert.Equal((FirstVersion, Bytes), _cache.CopyList[album.ID]);
        Assert.Empty(_cache.DeletedList);
    }

    [Fact]
    public async Task GetAlbumArtUri_AThrownFailure_IsNull_KeepsTheOldCopy_AndIsTriedAgainNextTime()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        await SetArtTime(album, FirstVersion.AddHours(1));
        _api.AlbumArtHandler = _ => throw new HttpRequestException("The network is down.");

        Assert.Null(await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full));
        _api.AlbumArtHandler = _ => Bytes;

        Assert.Equal(Uri(Bytes), await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full));
        Assert.Equal((FirstVersion.AddHours(1), Bytes), _cache.CopyList[album.ID]);
    }

    [Fact]
    public async Task GetAlbumArtUri_ManyCallsForOneAlbumAtOnce_MakeOneRequest()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        TaskCompletionSource gate = new();
        _api.AlbumArtGate = gate.Task;

        List<Task<string?>> callList = [.. Enumerable.Range(0, 20).Select(_ => _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full))];
        gate.SetResult();
        string?[] resultList = await Task.WhenAll(callList);

        Assert.Single(_api.AlbumArtRequestList);
        Assert.All(resultList, x => Assert.Equal(Uri(Bytes), x));
    }

    [Fact]
    public async Task GetAlbumArtVersion_AnUnknownAlbum_IsNull()
    {
        Assert.Null(await _service.GetAlbumArtVersion(Guid.CreateVersion7()));
    }

    [Fact]
    public async Task GetAlbumArtVersion_AnAlbumWithNoArtTime_IsNull()
    {
        ResponseAlbum album = await SeedAlbum(null);

        Assert.Null(await _service.GetAlbumArtVersion(album.ID));
    }

    [Fact]
    public async Task GetAlbumArtVersion_AnAlbumWithPicture_IsItsArtTime_AndMakesNoRequest()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);

        DateTime? version = await _service.GetAlbumArtVersion(album.ID);

        Assert.Equal(FirstVersion, version);
        Assert.Empty(_api.AlbumArtRequestList);
    }

    [Fact]
    public async Task Changed_IsRaised_WhenTheVersionWasOnlyAskedThroughGetAlbumArtVersion()
    {
        ResponseAlbum album = await SeedAlbum(null);
        await _service.GetAlbumArtVersion(album.ID);
        TaskCompletionSource raised = new();
        _service.Changed += () => raised.TrySetResult();

        await SetArtTime(album, FirstVersion);
        _sync.RaiseChanged();

        await raised.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Changed_IsRaised_WhenAnAlbumsArtTimeChangesInTheMetadataSync()
    {
        ResponseAlbum album = await SeedAlbum(null);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        TaskCompletionSource raised = new();
        _service.Changed += () => raised.TrySetResult();

        await SetArtTime(album, FirstVersion);
        _sync.RaiseChanged();

        await raised.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(Uri(Bytes), await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task Changed_IsNotRaised_WhenNoArtTimeChanged()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        int raisedCount = 0;
        _service.Changed += () => Interlocked.Increment(ref raisedCount);

        _sync.RaiseChanged();
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        Assert.Equal(0, raisedCount);
    }

    [Fact]
    public async Task Changed_AnAlbumThatIsGone_HasItsCopyDeleted()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);
        TaskCompletionSource raised = new();
        _service.Changed += () => raised.TrySetResult();

        await _store.Album.Delete(album.ID);
        _sync.RaiseChanged();

        await raised.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal([album.ID], _cache.DeletedList);
    }

    [Fact]
    public async Task GetAlbumArtUri_Small_AsksTheApiForSmall_AndKeepsTheCopyApartFromTheFullOne()
    {
        byte[] small = [0xFF, 0xD8, 9];
        _api.SmallAlbumArtHandler = _ => small;
        ResponseAlbum album = await SeedAlbum(FirstVersion);

        string? smallUri = await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Small);
        string? fullUri = await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full);

        Assert.Equal(Uri(small), smallUri);
        Assert.Equal(Uri(Bytes), fullUri);
        Assert.Equal([ArtResolutionEnum.Small, ArtResolutionEnum.Full], _api.AlbumArtResolutionList);
        Assert.Equal((FirstVersion, small), _cache.SmallCopyList[album.ID]);
        Assert.Equal((FirstVersion, Bytes), _cache.CopyList[album.ID]);
    }

    [Fact]
    public async Task GetAlbumArtUri_Small_ASecondCall_AndAFreshService_MakeNoRequest()
    {
        ResponseAlbum album = await SeedAlbum(FirstVersion);
        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Small);
        ArtService restarted = new(_api, _cache, _store, _sync);

        await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Small);
        await restarted.GetAlbumArtUri(album.ID, ArtResolutionEnum.Small);

        Assert.Single(_api.AlbumArtRequestList);
    }

    [Fact]
    public async Task GetAlbumArtUri_Small_NoPictureOnTheServer_IsRememberedForFullToo()
    {
        _api.AlbumArtHandler = _ => null;
        ResponseAlbum album = await SeedAlbum(FirstVersion);

        Assert.Null(await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Small));
        Assert.Null(await _service.GetAlbumArtUri(album.ID, ArtResolutionEnum.Full));

        Assert.Single(_api.AlbumArtRequestList);
    }

    [Fact]
    public async Task GetAlbumArt_Bytes_AreTheFullPicture()
    {
        _api.SmallAlbumArtHandler = _ => [1];
        ResponseAlbum album = await SeedAlbum(FirstVersion);

        Assert.Equal(Bytes, await _service.GetAlbumArt(album.ID));
        Assert.Equal([ArtResolutionEnum.Full], _api.AlbumArtResolutionList);
    }

    [Fact]
    public async Task GetPlaylistArtUri_Small_AsksTheApiForSmall_AndCachesItApartFromFull()
    {
        Guid playlistID = Guid.CreateVersion7();
        byte[] small = [0xFF, 0xD8, 4];
        _api.PlaylistArtHandler = (_, resolution) => resolution == ArtResolutionEnum.Small ? small : Bytes;

        string? smallUri = await _service.GetPlaylistArtUri(playlistID, FirstVersion, ArtResolutionEnum.Small);
        string? fullUri = await _service.GetPlaylistArtUri(playlistID, FirstVersion, ArtResolutionEnum.Full);
        await _service.GetPlaylistArtUri(playlistID, FirstVersion, ArtResolutionEnum.Small);

        Assert.Equal(Uri(small), smallUri);
        Assert.Equal(Uri(Bytes), fullUri);
        Assert.Equal([(playlistID, ArtResolutionEnum.Small), (playlistID, ArtResolutionEnum.Full)], _api.PlaylistArtRequestList);
    }
}
