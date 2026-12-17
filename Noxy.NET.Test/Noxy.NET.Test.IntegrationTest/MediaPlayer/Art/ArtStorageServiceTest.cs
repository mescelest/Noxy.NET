using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Persistence.Services;

namespace Noxy.NET.Test.MediaPlayer.Art;

public class ArtStorageServiceTest : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly ConfigStorage _config;

    public ArtStorageServiceTest()
    {
        _config = new() { RootPath = _root, AllowedExtensionList = ["mp3"] };
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    private ArtStorageService Create()
    {
        return new(Options.Create(_config));
    }

    private string AlbumFolder()
    {
        return Path.Combine(_root, _config.AlbumArtFolderName);
    }

    private static byte[] ReadAll(Stream? stream)
    {
        Assert.NotNull(stream);
        using (stream)
        {
            using MemoryStream copy = new();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }

    [Fact]
    public async Task SaveAlbumArt_ThenOpen_ReturnsTheSameBytes()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        byte[] jpeg = [0xFF, 0xD8, 1, 2, 3];

        await service.SaveArt(albumID, jpeg, TestContext.Current.CancellationToken);

        Assert.Equal(jpeg, ReadAll(service.OpenArt(albumID)));
    }

    [Fact]
    public async Task SaveAlbumArt_Again_ReplacesTheBytes()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        await service.SaveArt(albumID, [1, 2, 3], TestContext.Current.CancellationToken);

        await service.SaveArt(albumID, [9, 8], TestContext.Current.CancellationToken);

        Assert.Equal([9, 8], ReadAll(service.OpenArt(albumID)));
    }

    [Fact]
    public void OpenAlbumArt_OfAnUnknownAlbum_ReturnsNull()
    {
        Assert.Null(Create().OpenArt(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteAlbumArt_RemovesTheFile_AndIsHarmlessTwice()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        await service.SaveArt(albumID, [1], TestContext.Current.CancellationToken);

        service.DeleteArt(albumID);
        service.DeleteArt(albumID);

        Assert.Null(service.OpenArt(albumID));
        Assert.Empty(Directory.GetFiles(AlbumFolder()));
    }

    [Fact]
    public void DeleteAlbumArt_OfAnUnknownAlbum_IsHarmless()
    {
        Create().DeleteArt(Guid.NewGuid());
    }

    [Fact]
    public async Task SaveAlbumArt_LeavesOnlyTheFinalFile_NoTemporaryOne()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();

        await service.SaveArt(albumID, [1, 2], TestContext.Current.CancellationToken);
        await service.SaveArt(albumID, [3, 4], TestContext.Current.CancellationToken);

        string[] files = Directory.GetFiles(AlbumFolder());
        Assert.Single(files);
        Assert.Equal($"{albumID}.jpg", Path.GetFileName(files[0]));
    }

    [Fact]
    public async Task OpenAlbumArt_NeverReturnsAHalfWrittenFile_LeftByAnInterruptedSave()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        File.WriteAllBytes(Path.Combine(AlbumFolder(), $"{albumID}.jpg.tmp"), [1]);

        Assert.Null(service.OpenArt(albumID));

        await service.SaveArt(albumID, [5, 6], TestContext.Current.CancellationToken);
        Assert.Equal([5, 6], ReadAll(service.OpenArt(albumID)));
    }

    [Fact]
    public async Task SaveAlbumArt_WhileAReaderHasTheOldFileOpen_StillSaves()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        await service.SaveArt(albumID, [1, 2], TestContext.Current.CancellationToken);

        using Stream? reader = service.OpenArt(albumID);
        await service.SaveArt(albumID, [3, 4], TestContext.Current.CancellationToken);

        Assert.Equal([3, 4], ReadAll(service.OpenArt(albumID)));
    }

    [Fact]
    public async Task ConfiguredFolderName_IsTheOneThatIsUsed()
    {
        _config.AlbumArtFolderName = "covers";
        ArtStorageService service = Create();
        Guid albumID = Guid.CreateVersion7();

        await service.SaveArt(albumID, [1, 2], TestContext.Current.CancellationToken);

        Assert.True(File.Exists(Path.Combine(_root, "covers", $"{albumID}.jpg")));
        Assert.False(Directory.Exists(Path.Combine(_root, "albumart")));
    }

    [Fact]
    public void OpenSmallArt_NoSmall_IsNull()
    {
        Assert.Null(Create().OpenSmallArt(Guid.NewGuid()));
    }

    [Fact]
    public async Task SaveSmallArt_ThenOpenSmallArt_ReturnsTheBytes_AndLeavesTheFullOne()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        await service.SaveArt(albumID, [1, 2, 3], TestContext.Current.CancellationToken);

        await service.SaveSmallArt(albumID, [9, 8], TestContext.Current.CancellationToken);

        Assert.Equal([9, 8], ReadAll(service.OpenSmallArt(albumID)));
        Assert.Equal([1, 2, 3], ReadAll(service.OpenArt(albumID)));
    }

    [Fact]
    public async Task SaveSmallArt_Twice_Replaces_AndLeavesNoTemporaryFile()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();

        await service.SaveSmallArt(albumID, [1], TestContext.Current.CancellationToken);
        await service.SaveSmallArt(albumID, [2], TestContext.Current.CancellationToken);

        Assert.Equal([2], ReadAll(service.OpenSmallArt(albumID)));
        Assert.Equal($"{albumID}.small.jpg", Path.GetFileName(Assert.Single(Directory.GetFiles(AlbumFolder()))));
    }

    [Fact]
    public async Task SaveArt_RemovesTheSmallOne()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        await service.SaveArt(albumID, [1], TestContext.Current.CancellationToken);
        await service.SaveSmallArt(albumID, [9], TestContext.Current.CancellationToken);

        await service.SaveArt(albumID, [2], TestContext.Current.CancellationToken);

        Assert.Null(service.OpenSmallArt(albumID));
        Assert.Equal([2], ReadAll(service.OpenArt(albumID)));
    }

    [Fact]
    public async Task DeleteArt_RemovesBoth()
    {
        ArtStorageService service = Create();
        Guid albumID = Guid.NewGuid();
        await service.SaveArt(albumID, [1], TestContext.Current.CancellationToken);
        await service.SaveSmallArt(albumID, [9], TestContext.Current.CancellationToken);

        service.DeleteArt(albumID);

        Assert.Null(service.OpenArt(albumID));
        Assert.Null(service.OpenSmallArt(albumID));
    }
}
