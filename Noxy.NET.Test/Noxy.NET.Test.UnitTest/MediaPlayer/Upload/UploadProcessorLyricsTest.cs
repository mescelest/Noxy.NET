using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Models.Upload;
using Noxy.NET.MediaPlayer.Application.Notifications.Media;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Upload;

public class UploadProcessorLyricsTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();

    private readonly ConfigStorage _config = new() { RootPath = "x", AllowedExtensionList = ["mp3"] };
    private readonly FakeStore _store = new();
    private readonly FakeFileStorageService _storage = new();
    private readonly FakePublisher _publisher = new();
    private readonly FakeMediaTagReadingService _tagReader = new();
    private readonly FakeLogger<UploadProcessor> _logger = new();
    private readonly NameKeyService _nameKey = new();
    private readonly UploadProcessor _processor;

    public UploadProcessorLyricsTest()
    {
        _processor = new(new FakeUnitOfWorkFactory(_store), _storage, _tagReader, new MetadataResolutionService(_nameKey, new CreditSplittingService(_nameKey)), new FakeAlbumArtService(), new FakeLoudnessMeasurementService(), _publisher, _nameKey,
            Options.Create(_config), _logger);
    }

    private string Key(string title = "Song", string? album = "Album", string? artist = "Artist") => LyricsKey.Build(_nameKey, title, album, artist);

    private void AddJob(string title = "Song")
    {
        EntityMediaUploadJob job = new()
        {
            UserID = UserID,
            StagedFileName = $"{Guid.CreateVersion7()}.mp3",
            Title = title,
            TitleWasSent = true,
            ContentType = "audio/mpeg",
            SizeBytes = 100,
            ContentHash = $"{Guid.NewGuid():N}{Guid.NewGuid():N}"
        };

        _store.MediaUploadJobList.Add(job);
        _storage.Staged[job.StagedFileName] = new byte[100];
    }

    private void Tag(string? lyrics, string? album = "Album", string? artist = "Artist")
    {
        _tagReader.Result = new(null, artist is null ? [] : [artist], album, [], [], null, null, null, null, null, null, Lyrics: lyrics);
    }

    private EntityLyrics AddLyrics(string text, string key)
    {
        EntityLyrics lyrics = new() { UserID = UserID, Title = "Song", MatchKey = key, Text = text };
        _store.LyricsList.Add(lyrics);
        return lyrics;
    }

    private Task Process() => _processor.ProcessNext(TestContext.Current.CancellationToken);

    [Fact]
    public async Task Upload_CouplesToExistingLyricsWithTheSameKey()
    {
        EntityLyrics existing = AddLyrics("mine", Key());
        Tag(null);
        AddJob();

        await Process();

        Assert.Equal(existing.ID, Assert.Single(_store.MediaFileList).LyricsID);
        Assert.Single(_store.LyricsList);
    }

    [Fact]
    public async Task Upload_ExistingLyrics_NeverOverwrittenByTagLyrics()
    {
        EntityLyrics existing = AddLyrics("mine", Key());
        Tag("something else");
        AddJob();

        await Process();

        Assert.Equal("mine", Assert.Single(_store.LyricsList).Text);
        Assert.Equal(existing.ID, Assert.Single(_store.MediaFileList).LyricsID);
    }

    [Fact]
    public async Task Upload_PlainTagLyrics_CreateAndCoupleARecord()
    {
        Tag("la la\nla");
        AddJob();

        await Process();

        EntityLyrics lyrics = Assert.Single(_store.LyricsList);
        Assert.Equal(lyrics.ID, Assert.Single(_store.MediaFileList).LyricsID);
        Assert.Equal("Song", lyrics.Title);
        Assert.Equal("Artist", lyrics.Artist);
        Assert.Equal("Album", lyrics.Album);
        Assert.Equal("la la\nla", lyrics.Text);
        Assert.False(lyrics.IsTimed);
        Assert.Equal(Key(), lyrics.MatchKey);
        Assert.Equal(UserID, lyrics.UserID);
    }

    [Fact]
    public async Task Upload_TagLyricsThatAreLrc_AreTimed()
    {
        Tag("[00:01.00]one\n[00:02.00]two");
        AddJob();

        await Process();

        Assert.True(Assert.Single(_store.LyricsList).IsTimed);
    }

    [Fact]
    public async Task Upload_NoLyricsAnywhere_LeavesLyricsIDNull()
    {
        Tag(null);
        AddJob();

        await Process();

        Assert.Null(Assert.Single(_store.MediaFileList).LyricsID);
        Assert.Empty(_store.LyricsList);
    }

    [Fact]
    public async Task Upload_BlankTagLyrics_CreateNothing()
    {
        Tag("  \n ");
        AddJob();

        await Process();

        Assert.Null(Assert.Single(_store.MediaFileList).LyricsID);
        Assert.Empty(_store.LyricsList);
    }

    [Fact]
    public async Task Upload_NoAlbumAndNoArtist_UsesAKeyWithEmptyParts()
    {
        Tag("words", album: null, artist: null);
        AddJob();

        await Process();

        Assert.Equal(Key(album: null, artist: null), Assert.Single(_store.LyricsList).MatchKey);
    }

    [Fact]
    public async Task Upload_SecondSongWithTheSameKeyAndTagLyrics_CouplesToTheFirstRecord()
    {
        Tag("words");
        AddJob();
        AddJob();

        await Process();
        await Process();

        EntityLyrics lyrics = Assert.Single(_store.LyricsList);
        Assert.Equal(2, _store.MediaFileList.Count);
        Assert.All(_store.MediaFileList, x => Assert.Equal(lyrics.ID, x.LyricsID));
    }

    [Fact]
    public async Task Upload_TheLyricsAreDeletedBeforeTheSongIsSaved_RunsAgain_AndSucceedsWithNoLyrics()
    {
        AddLyrics("mine", Key());
        Tag(null);
        AddJob();

        // Another request deletes the lyrics after this one found them, and the save then finds nothing to point at.
        _store.OnCommit = () => _store.LyricsList.Clear();
        _store.ItemChangedCommitCount = 1;

        await Process();

        Assert.Null(Assert.Single(_store.MediaFileList).LyricsID);
        Assert.Single(_publisher.GetList<NotificationUploadSucceeded>());
        Assert.Empty(_publisher.GetList<NotificationUploadFailed>());
    }

    [Fact]
    public async Task Upload_LyricsStepThrows_StillSucceeds_WithNoLyrics()
    {
        _store.LyricsAddFailure = new InvalidOperationException("boom");
        Tag("words");
        AddJob();

        await Process();

        Assert.Null(Assert.Single(_store.MediaFileList).LyricsID);
        Assert.Single(_publisher.GetList<NotificationUploadSucceeded>());
        Assert.Contains(_logger.EntryList, x => x.Level == LogLevel.Warning);
    }
}
