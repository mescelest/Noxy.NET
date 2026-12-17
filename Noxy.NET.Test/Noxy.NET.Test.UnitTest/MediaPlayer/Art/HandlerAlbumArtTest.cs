using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Handlers.Metadata.Album;
using Noxy.NET.MediaPlayer.Application.Models.Metadata;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Art;

public class HandlerAlbumArtTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();
    private static readonly DateTime ArtTime = new(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);
    private static readonly byte[] SmallBytes = [0xFF, 0xD8, 5, 5];

    private readonly FakeStore _store = new();
    private readonly FakeArtStorageService _storage = new();
    private readonly HandlerAlbumArt _handler;

    public HandlerAlbumArtTest()
    {
        _handler = new(new FakeUnitOfWorkFactory(_store), new ETagService(), _storage, new SmallArtService(_storage, new FakeThumbnailService { Result = SmallBytes }, Options.Create(new ConfigArt())));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private EntityAlbum Seed(Guid? userID = null, DateTime? timeArtModified = null, byte[]? picture = null)
    {
        EntityAlbum album = new() { UserID = userID ?? UserID, Title = "A", TitleKey = "a", IdentityKey = "a|", TimeArtModified = timeArtModified };
        _store.AlbumList.Add(album);
        if (picture is not null) _storage.AlbumArtList[album.ID] = picture;
        return album;
    }

    private Task<ArtPicture?> Get(Guid albumID, string? ifNoneMatch = null, Guid? userID = null, ArtResolutionEnum resolution = ArtResolutionEnum.Full)
    {
        return _handler.Handle(new(userID ?? UserID, albumID, ifNoneMatch, resolution), Token).AsTask();
    }

    [Fact]
    public async Task Handle_ReturnsTheBytesAndAQuotedETag()
    {
        EntityAlbum album = Seed(timeArtModified: ArtTime, picture: [1, 2, 3]);

        ArtPicture? picture = await Get(album.ID);

        Assert.NotNull(picture);
        Assert.Equal<byte[]?>([1, 2, 3], picture.Bytes);
        Assert.Matches("^\"[0-9a-f]{64}\"$", picture.ETag);
    }

    [Fact]
    public async Task Handle_AMatchingIfNoneMatch_ReturnsTheETagAndNoBytes()
    {
        EntityAlbum album = Seed(timeArtModified: ArtTime, picture: [1, 2, 3]);
        ArtPicture? first = await Get(album.ID);
        Assert.NotNull(first);

        ArtPicture? second = await Get(album.ID, first.ETag);

        Assert.NotNull(second);
        Assert.Equal(first.ETag, second.ETag);
        Assert.Null(second.Bytes);
    }

    [Fact]
    public async Task Handle_TheETagFollowsTheArtTime_AndAStaleOneGetsTheBytes()
    {
        EntityAlbum album = Seed(timeArtModified: ArtTime, picture: [1, 2, 3]);
        ArtPicture? before = await Get(album.ID);
        Assert.NotNull(before);

        album.TimeArtModified = ArtTime.AddMinutes(1);
        ArtPicture? after = await Get(album.ID, before.ETag);

        Assert.NotNull(after);
        Assert.NotEqual(before.ETag, after.ETag);
        Assert.NotNull(after.Bytes);
    }

    [Fact]
    public async Task Handle_AnAlbumWithNoPicture_ReturnsNull()
    {
        EntityAlbum album = Seed();

        Assert.Null(await Get(album.ID));
    }

    [Fact]
    public async Task Handle_AnUnknownAlbum_ReturnsNull()
    {
        Assert.Null(await Get(Guid.CreateVersion7()));
    }

    [Fact]
    public async Task Handle_AnotherUsersAlbum_ReturnsNull()
    {
        EntityAlbum album = Seed(Guid.CreateVersion7(), ArtTime, [1]);

        Assert.Null(await Get(album.ID));
    }

    [Fact]
    public async Task Handle_WhenTheFileIsGone_ReturnsNull()
    {
        EntityAlbum album = Seed(timeArtModified: ArtTime);

        Assert.Null(await Get(album.ID));
    }

    [Fact]
    public async Task Handle_Small_ReturnsTheSmallBytes()
    {
        EntityAlbum album = Seed(timeArtModified: ArtTime, picture: [1, 2, 3]);

        ArtPicture? picture = await Get(album.ID, resolution: ArtResolutionEnum.Small);

        Assert.NotNull(picture);
        Assert.Equal<byte[]?>(SmallBytes, picture.Bytes);
    }

    [Fact]
    public async Task Handle_Small_TheETagDiffersFromTheFullOne_AndEachMatchesOnlyItsOwnSize()
    {
        EntityAlbum album = Seed(timeArtModified: ArtTime, picture: [1, 2, 3]);
        ArtPicture? full = await Get(album.ID);
        ArtPicture? small = await Get(album.ID, resolution: ArtResolutionEnum.Small);
        Assert.NotNull(full);
        Assert.NotNull(small);
        Assert.NotEqual(full.ETag, small.ETag);

        ArtPicture? smallWithSmallTag = await Get(album.ID, small.ETag, resolution: ArtResolutionEnum.Small);
        ArtPicture? smallWithFullTag = await Get(album.ID, full.ETag, resolution: ArtResolutionEnum.Small);
        ArtPicture? fullWithSmallTag = await Get(album.ID, small.ETag);

        Assert.Null(smallWithSmallTag?.Bytes);
        Assert.NotNull(smallWithFullTag?.Bytes);
        Assert.NotNull(fullWithSmallTag?.Bytes);
    }

    [Fact]
    public async Task Handle_Small_AnAlbumWithNoPicture_ReturnsNull()
    {
        EntityAlbum album = Seed(timeArtModified: ArtTime);

        Assert.Null(await Get(album.ID, resolution: ArtResolutionEnum.Small));
    }
}
