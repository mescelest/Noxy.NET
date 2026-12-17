using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Art;

public class SmallArtServiceTest
{
    private static readonly byte[] Small = [0xFF, 0xD8, 7, 7];

    private readonly FakeArtStorageService _storage = new();
    private readonly FakeThumbnailService _thumbnail = new() { Result = Small };
    private readonly SmallArtService _service;

    public SmallArtServiceTest()
    {
        _service = new(_storage, _thumbnail, Options.Create(new ConfigArt { SmallThumbnailMaxPixels = 150 }));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetSmall_NoFullPicture_IsNull()
    {
        Assert.Null(await _service.GetSmall(Guid.NewGuid(), Token));
        Assert.Empty(_thumbnail.ImageList);
    }

    [Fact]
    public async Task GetSmall_FullOnly_MakesSavesAndReturnsTheSmall_AtTheConfiguredSize()
    {
        Guid id = Guid.NewGuid();
        _storage.AlbumArtList[id] = [1, 2, 3];

        byte[]? bytes = await _service.GetSmall(id, Token);

        Assert.Equal(Small, bytes);
        Assert.Equal(Small, _storage.SmallArtList[id]);
        Assert.Equal([1, 2, 3], Assert.Single(_thumbnail.ImageList));
        Assert.Equal(150, Assert.Single(_thumbnail.MaxPixelsList));
    }

    [Fact]
    public async Task GetSmall_SecondCall_ReadsTheSavedFile_WithoutAnotherResize()
    {
        Guid id = Guid.NewGuid();
        _storage.AlbumArtList[id] = [1, 2, 3];

        await _service.GetSmall(id, Token);
        byte[]? second = await _service.GetSmall(id, Token);

        Assert.Equal(Small, second);
        Assert.Single(_thumbnail.ImageList);
    }

    [Fact]
    public async Task GetSmall_ManyAtOnce_ResizesOnce_AndEveryCallGetsTheBytes()
    {
        Guid id = Guid.NewGuid();
        _storage.AlbumArtList[id] = [1, 2, 3];
        _thumbnail.Gate = new(false);

        List<Task<byte[]?>> callList = [.. Enumerable.Range(0, 20).Select(_ => _service.GetSmall(id, Token))];
        SpinWait.SpinUntil(() => _thumbnail.ImageList.Count > 0, TimeSpan.FromSeconds(5));
        _thumbnail.Gate.Set();
        byte[]?[] resultList = await Task.WhenAll(callList);

        Assert.All(resultList, x => Assert.Equal(Small, x));
        Assert.Single(_thumbnail.ImageList);
    }

    [Fact]
    public async Task GetSmall_ResizeFails_IsNull_AndSavesNothing()
    {
        Guid id = Guid.NewGuid();
        _storage.AlbumArtList[id] = [1, 2, 3];
        _thumbnail.Result = null;

        Assert.Null(await _service.GetSmall(id, Token));
        Assert.Empty(_storage.SmallArtList);
    }
}
