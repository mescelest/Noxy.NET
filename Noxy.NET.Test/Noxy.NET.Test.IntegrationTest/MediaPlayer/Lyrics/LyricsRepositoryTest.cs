using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.MediaPlayer.Persistence.Tables.Media;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class LyricsRepositoryTest : IDisposable
{
    private readonly DatabaseFixture _fixture = new();
    private readonly NameKeyService _nameKey = new();
    private readonly Dictionary<(Guid, string), Guid> _albumIDMap = [];
    private readonly Dictionary<(Guid, string), Guid> _artistIDMap = [];

    public void Dispose()
    {
        _fixture.Dispose();
    }

    private CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<EntityUser> CreateUser(string email = "user@example.com")
    {
        EntityUser user = new() { Email = email };

        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        uow.Authentication.AddUser(user);
        await uow.Commit(Token);

        return user;
    }

    // A song with a title, and optionally an album and a first artist, as an upload leaves it.
    private async Task<EntityMediaFile> CreateSong(Guid userID, string title, string? album = null, string? artist = null, Guid? lyricsID = null)
    {
        EntityMediaFile file = new()
        {
            FilePath = $"{Guid.CreateVersion7()}.mp3",
            ContentType = "audio/mpeg",
            SizeBytes = 1234,
            ContentHash = new('a', 64),
            UserID = userID,
            TimeModified = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            LyricsID = lyricsID
        };
        file.Metadata = new() { Title = title, MediaFileID = file.ID };

        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        if (album is not null)
        {
            // An album or artist is made once per user and key, like the upload resolves them.
            (Guid, string) albumKey = (userID, _nameKey.GetKey(album));
            if (!_albumIDMap.TryGetValue(albumKey, out Guid albumID))
            {
                EntityAlbum entity = new() { UserID = userID, Title = album, TitleKey = albumKey.Item2, IdentityKey = $"{albumKey.Item2}|" };
                uow.Metadata.AddAlbum(entity);
                _albumIDMap[albumKey] = albumID = entity.ID;
            }

            file.AlbumID = albumID;
        }

        uow.Media.AddMediaFile(file);
        if (artist is not null)
        {
            (Guid, string) artistKey = (userID, _nameKey.GetKey(artist));
            if (!_artistIDMap.TryGetValue(artistKey, out Guid artistID))
            {
                EntityArtist entity = new() { UserID = userID, Name = artist, NameKey = artistKey.Item2 };
                uow.Metadata.AddArtist(entity);
                _artistIDMap[artistKey] = artistID = entity.ID;
            }

            uow.Metadata.AddMediaFileArtist(new() { MediaFileID = file.ID, ArtistID = artistID, Position = 0 });
        }

        await uow.Commit(Token);
        return file;
    }

    private EntityLyrics CreateLyrics(Guid userID, string title = "Song", string? album = null, string? artist = null, string text = "la la")
    {
        return new()
        {
            UserID = userID,
            Title = title,
            Album = album,
            Artist = artist,
            MatchKey = LyricsKey.Build(_nameKey, title, album, artist),
            Text = text,
            IsTimed = false
        };
    }

    private async Task Save(EntityLyrics lyrics)
    {
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        uow.Lyrics.AddLyrics(lyrics);
        await uow.Commit(Token);
    }

    // The row as the database holds it.
    private async Task<TableMediaFile> ReadSong(Guid id)
    {
        await using DataContext context = _fixture.CreateContext();
        return await context.MediaFile.AsNoTracking().FirstAsync(x => x.ID == id, Token);
    }

    private async Task<EntityMediaFile> ReadSongEntity(Guid userID, Guid id)
    {
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        return (await uow.Media.GetMediaFileList(userID, Token)).Single(x => x.ID == id);
    }

    [Fact]
    public async Task AddAndFind_ByIdAndKey_ScopedToUser()
    {
        EntityUser user = await CreateUser();
        EntityUser other = await CreateUser("other@example.com");
        EntityLyrics lyrics = CreateLyrics(user.ID, "Song", "Album", "Artist", "text");
        await Save(lyrics);

        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        EntityLyrics? byID = await uow.Lyrics.FindLyrics(lyrics.ID, user.ID, Token);
        Assert.NotNull(byID);
        Assert.Equal("text", byID.Text);
        Assert.Equal("Artist", byID.Artist);
        Assert.Null(await uow.Lyrics.FindLyrics(lyrics.ID, other.ID, Token));
        Assert.Equal(lyrics.ID, (await uow.Lyrics.FindLyricsByKey(user.ID, lyrics.MatchKey, Token))?.ID);
        Assert.Null(await uow.Lyrics.FindLyricsByKey(other.ID, lyrics.MatchKey, Token));
    }

    [Fact]
    public async Task GetLyricsSummaryList_CountsSongs_OrderedByTitle()
    {
        EntityUser user = await CreateUser();
        EntityLyrics b = CreateLyrics(user.ID, "B");
        EntityLyrics a = CreateLyrics(user.ID, "A");
        await Save(b);
        await Save(a);
        await CreateSong(user.ID, "B", lyricsID: b.ID);
        await CreateSong(user.ID, "B again", lyricsID: b.ID);

        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        List<LyricsSummary> list = await uow.Lyrics.GetLyricsSummaryList(user.ID, Token);

        Assert.Equal(["A", "B"], list.Select(x => x.Lyrics.Title));
        Assert.Equal([0, 2], list.Select(x => x.SongCount));
    }

    [Fact]
    public async Task RemoveLyrics_SetsSongLyricsIDToNull_AndKeepsSongs()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile song = await CreateSong(user.ID, "Song", lyricsID: lyrics.ID);

        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            uow.Lyrics.RemoveLyrics((await uow.Lyrics.FindLyrics(lyrics.ID, user.ID, Token))!);
            await uow.Commit(Token);
        }

        Assert.Null((await ReadSong(song.ID)).LyricsID);
    }

    [Fact]
    public async Task RemoveSong_KeepsLyrics()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile song = await CreateSong(user.ID, "Song", lyricsID: lyrics.ID);

        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            uow.Media.RemoveMediaFile(await ReadSongEntity(user.ID, song.ID));
            await uow.Commit(Token);
        }

        await using IUnitOfWork check = _fixture.UoWFactory.Create();
        Assert.NotNull(await check.Lyrics.FindLyrics(lyrics.ID, user.ID, Token));
    }

    [Fact]
    public async Task DuplicateKeyForOneUser_Throws_ButAnotherUserMayHaveIt()
    {
        EntityUser user = await CreateUser();
        EntityUser other = await CreateUser("other@example.com");
        await Save(CreateLyrics(user.ID));

        await Assert.ThrowsAsync<MetadataKeyConflictException>(() => Save(CreateLyrics(user.ID, "  SONG ")));
        await Save(CreateLyrics(other.ID));
    }

    // One set of lyrics, the way a single upload couples it.
    private async Task<int> CoupleOne(IUnitOfWork uow, Guid userID, EntityLyrics lyrics, DateTime now)
    {
        Dictionary<Guid, int> countMap = await uow.Lyrics.CoupleSongListByKey(userID, new Dictionary<string, Guid> { [lyrics.MatchKey] = lyrics.ID }, now, Token);

        return countMap.GetValueOrDefault(lyrics.ID);
    }

    [Fact]
    public async Task Commit_ASongThatPointsAtLyricsThatAreGone_IsAnItemChangedException()
    {
        EntityUser user = await CreateUser();

        await Assert.ThrowsAsync<ItemChangedException>(() => CreateSong(user.ID, "Song", lyricsID: Guid.CreateVersion7()));
    }

    private async Task<int> SetSongList(Guid userID, EntityLyrics lyrics, DateTime now, params Guid[] idList)
    {
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        int count = await uow.Lyrics.SetSongList(userID, lyrics.ID, idList, now, Token);
        await uow.Commit(Token);

        return count;
    }

    [Fact]
    public async Task SetSongList_CouplesTheListExactly_AndUncouplesTheRest()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile keep = await CreateSong(user.ID, "Keep", lyricsID: lyrics.ID);
        EntityMediaFile drop = await CreateSong(user.ID, "Drop", lyricsID: lyrics.ID);
        EntityMediaFile add = await CreateSong(user.ID, "Add");
        EntityMediaFile untouched = await CreateSong(user.ID, "Untouched");
        DateTime now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        int count = await SetSongList(user.ID, lyrics, now, keep.ID, add.ID);

        Assert.Equal(2, count);
        Assert.Equal(lyrics.ID, (await ReadSong(keep.ID)).LyricsID);
        Assert.Equal(lyrics.ID, (await ReadSong(add.ID)).LyricsID);
        Assert.Null((await ReadSong(drop.ID)).LyricsID);
        Assert.Null((await ReadSong(untouched.ID)).LyricsID);
    }

    private async Task CoupleSong(Guid userID, EntityLyrics lyrics, Guid mediaFileID, DateTime now)
    {
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        await uow.Lyrics.CoupleSong(userID, lyrics.ID, mediaFileID, now, Token);
        await uow.Commit(Token);
    }

    [Fact]
    public async Task CoupleSong_MovesTheSong_BumpsItsModifiedTime_AndLeavesTheOtherSongsAlone()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityLyrics other = CreateLyrics(user.ID, "Other");
        await Save(other);
        EntityMediaFile coupled = await CreateSong(user.ID, "Coupled", lyricsID: lyrics.ID);
        EntityMediaFile moved = await CreateSong(user.ID, "Moved", lyricsID: other.ID);
        EntityMediaFile untouched = await CreateSong(user.ID, "Untouched", lyricsID: other.ID);
        DateTime now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        await CoupleSong(user.ID, lyrics, moved.ID, now);

        Assert.Equal(lyrics.ID, (await ReadSong(coupled.ID)).LyricsID);
        TableMediaFile movedTable = await ReadSong(moved.ID);
        Assert.Equal(lyrics.ID, movedTable.LyricsID);
        Assert.Equal(now, DateTime.SpecifyKind(movedTable.TimeModified, DateTimeKind.Utc));
        Assert.Equal(other.ID, (await ReadSong(untouched.ID)).LyricsID);
    }

    [Fact]
    public async Task CoupleSong_ForAnotherUsersSong_Throws_AndChangesNothing()
    {
        EntityUser user = await CreateUser();
        EntityUser stranger = await CreateUser("stranger@example.com");
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile foreign = await CreateSong(stranger.ID, "Foreign");

        await Assert.ThrowsAsync<MediaNotFoundException>(() => CoupleSong(user.ID, lyrics, foreign.ID, new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)));

        Assert.Null((await ReadSong(foreign.ID)).LyricsID);
    }

    [Fact]
    public async Task SetSongList_BumpsOnlyTheSongsThatChanged()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile keep = await CreateSong(user.ID, "Keep", lyricsID: lyrics.ID);
        EntityMediaFile drop = await CreateSong(user.ID, "Drop", lyricsID: lyrics.ID);
        EntityMediaFile add = await CreateSong(user.ID, "Add");
        DateTime now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        await SetSongList(user.ID, lyrics, now, keep.ID, add.ID);

        Assert.NotEqual(now, DateTime.SpecifyKind((await ReadSong(keep.ID)).TimeModified, DateTimeKind.Utc));
        Assert.Equal(now, DateTime.SpecifyKind((await ReadSong(add.ID)).TimeModified, DateTimeKind.Utc));
        Assert.Equal(now, DateTime.SpecifyKind((await ReadSong(drop.ID)).TimeModified, DateTimeKind.Utc));
    }

    [Fact]
    public async Task SetSongList_MovesASongFromOtherLyrics()
    {
        EntityUser user = await CreateUser();
        EntityLyrics mine = CreateLyrics(user.ID, "Mine");
        EntityLyrics other = CreateLyrics(user.ID, "Other");
        await Save(mine);
        await Save(other);
        EntityMediaFile song = await CreateSong(user.ID, "Song", lyricsID: other.ID);

        await SetSongList(user.ID, mine, DateTime.UtcNow, song.ID);

        Assert.Equal(mine.ID, (await ReadSong(song.ID)).LyricsID);
    }

    [Fact]
    public async Task SetSongList_AnEmptyList_UncouplesEverySong()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile song = await CreateSong(user.ID, "Song", lyricsID: lyrics.ID);

        int count = await SetSongList(user.ID, lyrics, DateTime.UtcNow);

        Assert.Equal(0, count);
        Assert.Null((await ReadSong(song.ID)).LyricsID);
    }

    [Fact]
    public async Task SetSongList_DuplicateIDs_AreCountedOnce()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile song = await CreateSong(user.ID, "Song");

        Assert.Equal(1, await SetSongList(user.ID, lyrics, DateTime.UtcNow, song.ID, song.ID));
    }

    [Fact]
    public async Task SetSongList_AnotherUsersSong_Throws_AndChangesNothing()
    {
        EntityUser user = await CreateUser();
        EntityUser other = await CreateUser("other@example.com");
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile mine = await CreateSong(user.ID, "Mine");
        EntityMediaFile theirs = await CreateSong(other.ID, "Theirs");

        await Assert.ThrowsAsync<MediaNotFoundException>(() => SetSongList(user.ID, lyrics, DateTime.UtcNow, mine.ID, theirs.ID));

        Assert.Null((await ReadSong(mine.ID)).LyricsID);
        Assert.Null((await ReadSong(theirs.ID)).LyricsID);
    }

    [Fact]
    public async Task SetSongList_AnUnknownSong_Throws()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);

        await Assert.ThrowsAsync<MediaNotFoundException>(() => SetSongList(user.ID, lyrics, DateTime.UtcNow, Guid.CreateVersion7()));
    }

    [Fact]
    public async Task MoveSongList_CouplesEverySongOfTheOtherLyricsToTheTarget_AndBumpsThem()
    {
        EntityUser user = await CreateUser();
        EntityLyrics from = CreateLyrics(user.ID, "From");
        EntityLyrics to = CreateLyrics(user.ID, "To");
        await Save(from);
        await Save(to);
        EntityMediaFile moved = await CreateSong(user.ID, "Moved", lyricsID: from.ID);
        EntityMediaFile stays = await CreateSong(user.ID, "Stays", lyricsID: to.ID);
        EntityMediaFile unrelated = await CreateSong(user.ID, "Unrelated");
        DateTime now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            await uow.Lyrics.MoveSongList(from.ID, to.ID, now, Token);
            await uow.Commit(Token);
        }

        TableMediaFile movedRow = await ReadSong(moved.ID);
        Assert.Equal(to.ID, movedRow.LyricsID);
        Assert.Equal(now, DateTime.SpecifyKind(movedRow.TimeModified, DateTimeKind.Utc));
        Assert.Equal(to.ID, (await ReadSong(stays.ID)).LyricsID);
        Assert.NotEqual(now, DateTime.SpecifyKind((await ReadSong(stays.ID)).TimeModified, DateTimeKind.Utc));
        Assert.Null((await ReadSong(unrelated.ID)).LyricsID);
    }

    [Fact]
    public async Task ARenamingSave_ThatTakesTheKeyOfLyricsItDeletes_WorksInOneCommit()
    {
        EntityUser user = await CreateUser();
        EntityLyrics mine = CreateLyrics(user.ID, "Mine");
        EntityLyrics taken = CreateLyrics(user.ID, "Taken");
        await Save(mine);
        await Save(taken);
        EntityMediaFile song = await CreateSong(user.ID, "Taken", lyricsID: taken.ID);

        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            await uow.Lyrics.MoveSongList(taken.ID, mine.ID, DateTime.UtcNow, Token);
            uow.Lyrics.RemoveLyrics(taken);
            mine.Title = "Taken";
            mine.MatchKey = taken.MatchKey;
            uow.Lyrics.UpdateLyrics(mine);
            await uow.Commit(Token);
        }

        await using IUnitOfWork check = _fixture.UoWFactory.Create();
        EntityLyrics only = Assert.Single(await check.Lyrics.GetLyricsSummaryList(user.ID, Token)).Lyrics;
        Assert.Equal((mine.ID, taken.MatchKey), (only.ID, only.MatchKey));
        Assert.Equal(mine.ID, (await ReadSong(song.ID)).LyricsID);
    }

    [Fact]
    public async Task CoupleSongListByKey_SeveralKeysAtOnce_CouplesEachSongToItsOwnLyrics_AndCountsPerLyrics()
    {
        EntityUser user = await CreateUser();
        EntityLyrics a = CreateLyrics(user.ID, "A");
        EntityLyrics b = CreateLyrics(user.ID, "B");
        EntityMediaFile songA = await CreateSong(user.ID, "A");
        EntityMediaFile songB1 = await CreateSong(user.ID, "B");
        EntityMediaFile songB2 = await CreateSong(user.ID, "b");
        EntityMediaFile other = await CreateSong(user.ID, "C");

        Dictionary<Guid, int> countMap;
        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            uow.Lyrics.AddLyrics(a);
            uow.Lyrics.AddLyrics(b);
            countMap = await uow.Lyrics.CoupleSongListByKey(user.ID, new Dictionary<string, Guid> { [a.MatchKey] = a.ID, [b.MatchKey] = b.ID }, DateTime.UtcNow, Token);
            await uow.Commit(Token);
        }

        Assert.Equal(1, countMap[a.ID]);
        Assert.Equal(2, countMap[b.ID]);
        Assert.Equal(a.ID, (await ReadSong(songA.ID)).LyricsID);
        Assert.Equal(b.ID, (await ReadSong(songB1.ID)).LyricsID);
        Assert.Equal(b.ID, (await ReadSong(songB2.ID)).LyricsID);
        Assert.Null((await ReadSong(other.ID)).LyricsID);
    }

    [Fact]
    public async Task CoupleSongListByKey_OnlyUncoupledSongsWithTheKey_AndBumpsTimeModified()
    {
        EntityUser user = await CreateUser();
        EntityLyrics elsewhere = CreateLyrics(user.ID, "Other");
        await Save(elsewhere);
        EntityMediaFile match = await CreateSong(user.ID, "Song", "Album", "Artist");
        EntityMediaFile matchLoud = await CreateSong(user.ID, " SONG", "album", "ARTIST");
        EntityMediaFile alreadyCoupled = await CreateSong(user.ID, "Song", "Album", "Artist", elsewhere.ID);
        EntityMediaFile otherArtist = await CreateSong(user.ID, "Song", "Album", "Someone else");
        EntityMediaFile noAlbum = await CreateSong(user.ID, "Song", null, "Artist");
        EntityLyrics lyrics = CreateLyrics(user.ID, "Song", "Album", "Artist");
        DateTime now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        int count;
        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            uow.Lyrics.AddLyrics(lyrics);
            count = await CoupleOne(uow, user.ID, lyrics, now);
            await uow.Commit(Token);
        }

        Assert.Equal(2, count);
        TableMediaFile savedMatch = await ReadSong(match.ID);
        Assert.Equal(lyrics.ID, savedMatch.LyricsID);
        Assert.Equal(now, DateTime.SpecifyKind(savedMatch.TimeModified, DateTimeKind.Utc));
        Assert.Equal(lyrics.ID, (await ReadSong(matchLoud.ID)).LyricsID);
        Assert.Equal(elsewhere.ID, (await ReadSong(alreadyCoupled.ID)).LyricsID);
        Assert.Null((await ReadSong(otherArtist.ID)).LyricsID);
        Assert.Null((await ReadSong(noAlbum.ID)).LyricsID);
        Assert.NotEqual(now, DateTime.SpecifyKind((await ReadSong(otherArtist.ID)).TimeModified, DateTimeKind.Utc));
    }

    [Fact]
    public async Task CoupleSongListByKey_NeverTouchesAnotherUsersSongs()
    {
        EntityUser user = await CreateUser();
        EntityUser other = await CreateUser("other@example.com");
        EntityMediaFile theirs = await CreateSong(other.ID, "Song");
        EntityLyrics lyrics = CreateLyrics(user.ID);

        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            uow.Lyrics.AddLyrics(lyrics);
            Assert.Equal(0, await CoupleOne(uow, user.ID, lyrics, DateTime.UtcNow));
            await uow.Commit(Token);
        }

        Assert.Null((await ReadSong(theirs.ID)).LyricsID);
    }

    [Fact]
    public async Task UncoupleSongList_ClearsLyricsID_AndBumpsTimeModified()
    {
        EntityUser user = await CreateUser();
        EntityLyrics lyrics = CreateLyrics(user.ID);
        await Save(lyrics);
        EntityMediaFile song = await CreateSong(user.ID, "Song", lyricsID: lyrics.ID);
        DateTime now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            await uow.Lyrics.UncoupleSongList(lyrics.ID, now, Token);
            await uow.Commit(Token);
        }

        TableMediaFile saved = await ReadSong(song.ID);
        Assert.Null(saved.LyricsID);
        Assert.Equal(now, DateTime.SpecifyKind(saved.TimeModified, DateTimeKind.Utc));
    }
}
