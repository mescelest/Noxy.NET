using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.MediaPlayer.Persistence.Services;
using Noxy.NET.MediaPlayer.Persistence.Tables.Media;
using Noxy.NET.MediaPlayer.Persistence.Tables.Metadata;
using Noxy.NET.MediaPlayer.Persistence.Tables.Playlist;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class UserDataRemovalServiceTest : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly ConfigStorage _config;
    private readonly DatabaseFixture _fixture = new();
    private readonly FileStorageService _files;
    private readonly ArtStorageService _art;
    private readonly UserDataRemovalService _service;

    public UserDataRemovalServiceTest()
    {
        _config = new() { RootPath = _root };
        IOptions<ConfigStorage> options = Options.Create(_config);
        _files = new(options);
        _art = new(options);
        _service = new(new ContextFactory(_fixture), _files, _art);
    }

    public void Dispose()
    {
        _fixture.Dispose();
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string LibraryPath(string name) => Path.Combine(_root, _config.LibraryFolderName, name);
    private string StagingPath(string name) => Path.Combine(_root, _config.StagingFolderName, name);
    private string ArtPath(Guid albumID) => Path.Combine(_root, _config.AlbumArtFolderName, $"{albumID}.jpg");

    private async Task<Guid> AddUser(string email)
    {
        EntityUser user = new() { Email = email };
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        uow.Authentication.AddUser(user);
        await uow.Commit(Token);
        return user.ID;
    }

    // One of everything a user can own, with the files that go with them.
    private async Task<Guid> SeedData(Guid userID, string tag)
    {
        await using DataContext context = _fixture.CreateContext();
        DateTime now = DateTime.UtcNow;

        TableAlbum album = new() { UserID = userID, Title = tag, TitleKey = tag, IdentityKey = $"{userID}-{tag}", TimeModified = now, TimeCreated = now };
        context.Album.Add(album);
        context.Artist.Add(new() { UserID = userID, Name = tag, NameKey = $"{userID}-{tag}", TimeModified = now, TimeCreated = now });
        context.Genre.Add(new() { UserID = userID, Name = tag, NameKey = $"{userID}-{tag}", TimeModified = now, TimeCreated = now });
        context.Lyrics.Add(new() { UserID = userID, Title = tag, MatchKey = $"{userID}-{tag}", Text = "la", TimeModified = now, TimeCreated = now });
        context.UserSettingBoolean.Add(new() { UserID = userID, Key = tag, Value = true, TimeModified = now, TimeCreated = now });

        TableMediaFile file = new() { UserID = userID, FilePath = $"{tag}.mp3", ContentType = "audio/mpeg", SizeBytes = 3, ContentHash = tag, TimeModified = now, TimeCreated = now, AlbumID = album.ID };
        context.MediaFile.Add(file);
        TablePlaylist playlist = new() { UserID = userID, Name = tag, TimeModified = now, TimeCreated = now };
        playlist.EntryList.Add(new() { MediaFileID = file.ID, Position = 0, TimeCreated = now });
        context.Playlist.Add(playlist);
        context.MediaUploadJob.Add(new() { UserID = userID, StagedFileName = $"{tag}.staged", Title = tag, ContentType = "audio/mpeg", SizeBytes = 3, ContentHash = tag, TimeCreated = now });
        await context.SaveChangesAsync(Token);

        await File.WriteAllBytesAsync(LibraryPath($"{tag}.mp3"), [1, 2, 3], Token);
        await File.WriteAllBytesAsync(StagingPath($"{tag}.staged"), [1, 2, 3], Token);
        await _art.SaveAlbumArt(album.ID, [1, 2, 3], Token);
        return album.ID;
    }

    private async Task<int> CountRows(Guid userID)
    {
        await using DataContext context = _fixture.CreateContext();
        return await context.Album.CountAsync(x => x.UserID == userID, Token)
               + await context.Artist.CountAsync(x => x.UserID == userID, Token)
               + await context.Genre.CountAsync(x => x.UserID == userID, Token)
               + await context.Lyrics.CountAsync(x => x.UserID == userID, Token)
               + await context.UserSetting.CountAsync(x => x.UserID == userID, Token)
               + await context.MediaFile.CountAsync(x => x.UserID == userID, Token)
               + await context.Playlist.CountAsync(x => x.UserID == userID, Token)
               + await context.MediaUploadJob.CountAsync(x => x.UserID == userID, Token);
    }

    [Fact]
    public async Task Remove_DeletesEveryRowAndFileOfTheUser_AndNothingOfTheOthers()
    {
        Guid gone = await AddUser("gone@example.com");
        Guid kept = await AddUser("kept@example.com");
        Guid goneAlbum = await SeedData(gone, "gone");
        Guid keptAlbum = await SeedData(kept, "kept");
        int keptRows = await CountRows(kept);
        Assert.True(await CountRows(gone) > 0);

        await _service.Remove(gone, Token);

        Assert.Equal(0, await CountRows(gone));
        Assert.False(File.Exists(LibraryPath("gone.mp3")));
        Assert.False(File.Exists(StagingPath("gone.staged")));
        Assert.False(File.Exists(ArtPath(goneAlbum)));
        Assert.Equal(keptRows, await CountRows(kept));
        Assert.True(File.Exists(LibraryPath("kept.mp3")));
        Assert.True(File.Exists(StagingPath("kept.staged")));
        Assert.True(File.Exists(ArtPath(keptAlbum)));

        await using DataContext context = _fixture.CreateContext();
        Assert.Equal(0, await context.PlaylistEntry.CountAsync(x => x.Playlist!.UserID == gone, Token));
        Assert.True(await context.User.AnyAsync(x => x.ID == gone, Token));
    }

    [Fact]
    public async Task Remove_Twice_IsSafe_AlsoWhenTheFilesAreAlreadyGone()
    {
        Guid user = await AddUser("a@example.com");
        await SeedData(user, "a");
        File.Delete(LibraryPath("a.mp3"));

        await _service.Remove(user, Token);
        await _service.Remove(user, Token);

        Assert.Equal(0, await CountRows(user));
    }

    [Fact]
    public async Task Remove_AUserWithNothing_DoesNothing()
    {
        Guid user = await AddUser("empty@example.com");

        await _service.Remove(user, Token);

        Assert.Equal(0, await CountRows(user));
    }

    private sealed class ContextFactory(DatabaseFixture fixture) : IDbContextFactory<DataContext>
    {
        public DataContext CreateDbContext() => fixture.CreateContext();
    }
}
