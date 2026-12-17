using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Storage;
using Noxy.NET.MediaPlayer.Storage.Stores;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class DiskArtCacheStoreTest : IDisposable
{
    private static readonly DateTime Version = new(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);

    // A folder that does not exist yet, so the store has to create it.
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"art-cache-{Guid.CreateVersion7()}");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private DiskArtCacheStore Create()
    {
        return new(_folder);
    }

    [Fact]
    public async Task Get_WithNoCopy_ReturnsNull()
    {
        Assert.Null(await Create().Get(Guid.CreateVersion7(), Version, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task Save_ThenGet_ReturnsTheBytes_AlsoFromAFreshStore()
    {
        Guid id = Guid.CreateVersion7();
        await Create().Save(id, Version, ArtResolutionEnum.Full, [1, 2, 3]);

        Assert.Equal<byte[]?>([1, 2, 3], await Create().Get(id, Version, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task Get_OfAnotherVersion_ReturnsNull_AndKeepsTheCopy()
    {
        DiskArtCacheStore store = Create();
        Guid id = Guid.CreateVersion7();
        await store.Save(id, Version, ArtResolutionEnum.Full, [1]);

        Assert.Null(await store.Get(id, Version.AddSeconds(1), ArtResolutionEnum.Full));
        Assert.Equal<byte[]?>([1], await store.Get(id, Version, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task Save_OfANewVersion_ReplacesTheOldCopy_SoOnlyOneFileIsHeld()
    {
        DiskArtCacheStore store = Create();
        Guid id = Guid.CreateVersion7();
        await store.Save(id, Version, ArtResolutionEnum.Full, [1]);

        await store.Save(id, Version.AddHours(1), ArtResolutionEnum.Full, [2]);

        Assert.Null(await store.Get(id, Version, ArtResolutionEnum.Full));
        Assert.Equal<byte[]?>([2], await store.Get(id, Version.AddHours(1), ArtResolutionEnum.Full));
        Assert.Single(Directory.GetFiles(_folder, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Save_OfTheSameVersion_ReplacesTheBytes()
    {
        DiskArtCacheStore store = Create();
        Guid id = Guid.CreateVersion7();
        await store.Save(id, Version, ArtResolutionEnum.Full, [1]);

        await store.Save(id, Version, ArtResolutionEnum.Full, [7, 7]);

        Assert.Equal<byte[]?>([7, 7], await store.Get(id, Version, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task Delete_RemovesTheCopy_AndIsHarmlessForAnAlbumWithNone()
    {
        DiskArtCacheStore store = Create();
        Guid id = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();
        await store.Save(id, Version, ArtResolutionEnum.Full, [1]);
        await store.Save(other, Version, ArtResolutionEnum.Full, [2]);

        await store.Delete(id);
        await store.Delete(Guid.CreateVersion7());

        Assert.Null(await store.Get(id, Version, ArtResolutionEnum.Full));
        Assert.Equal<byte[]?>([2], await store.Get(other, Version, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task Get_LeavesAFileThatIsNotOurs_Alone()
    {
        DiskArtCacheStore store = Create();
        Guid id = Guid.CreateVersion7();
        await store.Save(id, Version, ArtResolutionEnum.Full, [1]);
        string folder = Directory.GetDirectories(_folder).Single();
        File.WriteAllBytes(Path.Combine(folder, "notes.txt"), [9]);

        await store.Delete(id);

        Assert.True(File.Exists(Path.Combine(folder, "notes.txt")));
    }

    [Fact]
    public async Task Clear_RemovesEveryCopy_AndIsHarmlessWhenThereAreNone()
    {
        DiskArtCacheStore store = Create();
        await store.Clear();
        Guid first = Guid.CreateVersion7();
        Guid second = Guid.CreateVersion7();
        await store.Save(first, Version, ArtResolutionEnum.Full, [1]);
        await store.Save(second, Version, ArtResolutionEnum.Full, [2]);

        await store.Clear();

        Assert.Null(await store.Get(first, Version, ArtResolutionEnum.Full));
        Assert.Null(await store.Get(second, Version, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task TheFolderName_IsTheOneGiven_ElseTheDefault()
    {
        Guid id = Guid.CreateVersion7();

        await new DiskArtCacheStore(_folder, "covers").Save(id, Version, ArtResolutionEnum.Full, [1]);
        await new DiskArtCacheStore(_folder).Save(id, Version, ArtResolutionEnum.Full, [2]);

        Assert.True(Directory.Exists(Path.Combine(_folder, "covers")));
        Assert.True(Directory.Exists(Path.Combine(_folder, StorageConstants.ArtCacheFolderName)));
        Assert.Equal<byte[]?>([1], await new DiskArtCacheStore(_folder, "covers").Get(id, Version, ArtResolutionEnum.Full));
        Assert.Equal<byte[]?>([2], await new DiskArtCacheStore(_folder).Get(id, Version, ArtResolutionEnum.Full));
    }

    [Fact]
    public async Task Save_BothResolutionsOfOneVersion_KeepsBoth()
    {
        DiskArtCacheStore store = Create();
        Guid id = Guid.CreateVersion7();

        await store.Save(id, Version, ArtResolutionEnum.Full, [1]);
        await store.Save(id, Version, ArtResolutionEnum.Small, [2]);

        Assert.Equal<byte[]?>([1], await store.Get(id, Version, ArtResolutionEnum.Full));
        Assert.Equal<byte[]?>([2], await store.Get(id, Version, ArtResolutionEnum.Small));
    }

    [Fact]
    public async Task Save_OfANewVersion_ReplacesOnlyThatResolutionsOldCopy()
    {
        DiskArtCacheStore store = Create();
        Guid id = Guid.CreateVersion7();
        await store.Save(id, Version, ArtResolutionEnum.Full, [1]);
        await store.Save(id, Version, ArtResolutionEnum.Small, [2]);

        await store.Save(id, Version.AddSeconds(1), ArtResolutionEnum.Small, [3]);

        Assert.Null(await store.Get(id, Version, ArtResolutionEnum.Small));
        Assert.Equal<byte[]?>([3], await store.Get(id, Version.AddSeconds(1), ArtResolutionEnum.Small));
        Assert.Equal<byte[]?>([1], await store.Get(id, Version, ArtResolutionEnum.Full));
        Assert.Equal(2, Directory.GetFiles(_folder, "*", SearchOption.AllDirectories).Length);
    }

    [Fact]
    public async Task Delete_AndClear_RemoveBothResolutions()
    {
        DiskArtCacheStore store = Create();
        Guid first = Guid.CreateVersion7();
        Guid second = Guid.CreateVersion7();
        foreach (Guid id in new[] { first, second })
        {
            await store.Save(id, Version, ArtResolutionEnum.Full, [1]);
            await store.Save(id, Version, ArtResolutionEnum.Small, [2]);
        }

        await store.Delete(first);
        Assert.Null(await store.Get(first, Version, ArtResolutionEnum.Full));
        Assert.Null(await store.Get(first, Version, ArtResolutionEnum.Small));
        Assert.NotNull(await store.Get(second, Version, ArtResolutionEnum.Small));
        Assert.Equal(2, Directory.GetFiles(_folder, "*", SearchOption.AllDirectories).Length);

        await store.Clear();
        Assert.Empty(Directory.GetFiles(_folder, "*", SearchOption.AllDirectories));
    }
}
