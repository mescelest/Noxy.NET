using System.IO.Compression;
using System.Net;
using System.Text;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ExportServiceTest
{
    private readonly FakeApiClient _api = new();
    private readonly FakeFileSaver _saver = new();
    private readonly FakeSettingService _setting = new();
    private readonly FakeSyncService _sync = new();
    private readonly FakeMetadataStore _store = new();
    private readonly RecordingExportProgress _progress = new();
    private readonly ExportService _service;

    public ExportServiceTest()
    {
        _service = new(_api, _saver, _setting, _sync, _store);
        _api.TaggedFileHandler = id => Task.FromResult(new ApiFileResponse(HttpStatusCode.OK, new MemoryStream(id.ToByteArray()), null, 16));
    }

    private static int TempFileCount => Directory.GetFiles(Path.GetTempPath(), "noxy-export-*").Length;

    private async Task<Guid> AddSong(string title, string? artist = null, string? album = null, string contentType = "audio/mpeg")
    {
        Guid id = Guid.CreateVersion7();
        await _store.SaveMediaFile(new() { ID = id, Title = title, Artist = artist, Album = album, ContentType = contentType, SizeBytes = 1, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow });

        return id;
    }

    private Guid AddLyrics(string title, string text, bool isTimed, string? artist = null, string? album = null)
    {
        Guid id = Guid.CreateVersion7();
        Func<Guid, ResponseLyricsSource> previous = _api.LyricsSourceHandler;
        _api.LyricsSourceHandler = requested => requested == id ? new() { ID = id, Title = title, Artist = artist, Album = album, IsTimed = isTimed, Text = text } : previous(requested);

        return id;
    }

    private static Dictionary<string, byte[]> ReadZip(byte[] bytes)
    {
        using ZipArchive archive = new(new MemoryStream(bytes));

        return archive.Entries.ToDictionary(x => x.FullName, x =>
        {
            using Stream stream = x.Open();
            using MemoryStream copy = new();
            stream.CopyTo(copy);

            return copy.ToArray();
        });
    }

    #region -- Songs --

    [Fact]
    public async Task OneSong_IsSavedAsASingleFile_NamedByThePattern()
    {
        _setting.SongExportPattern = "{artist} - {title}";
        Guid id = await AddSong("Song", "Artist");

        BulkResult result = await _service.ExportSongList([id], _progress);

        (string name, byte[] bytes) = Assert.Single(_saver.SavedList);
        Assert.Equal("Artist - Song.mp3", name);
        Assert.Equal(id.ToByteArray(), bytes);
        Assert.Equal(1, result.SucceededCount);
        Assert.Empty(result.FailedIDList);
        Assert.Equal(0, _progress.BeginCount);
    }

    [Fact]
    public async Task OneSong_OfAnUnknownType_GetsTheExtensionTheDownloaderGives()
    {
        Guid id = await AddSong("Mystery", contentType: "audio/x-unknown");

        await _service.ExportSongList([id], _progress);

        Assert.Equal("Mystery.bin", Assert.Single(_saver.SavedList).Name);
    }

    [Fact]
    public async Task OneSong_WithAFolderPattern_IsSavedUnderTheNameOnly()
    {
        _setting.SongExportPattern = "{artist}/{album}/{title}";
        Guid id = await AddSong("Song", "Artist", "Album");

        await _service.ExportSongList([id], _progress);

        Assert.Equal("Song.mp3", Assert.Single(_saver.SavedList).Name);
    }

    [Fact]
    public async Task SeveralSongs_AreOneZip_WithEntriesAtTheirPaths_AndCollisionsNumbered()
    {
        Guid first = await AddSong("Same");
        Guid second = await AddSong("Same");
        Guid third = await AddSong("Other", contentType: "audio/flac");

        BulkResult result = await _service.ExportSongList([first, second, third], _progress);

        (string name, byte[] bytes) = Assert.Single(_saver.SavedList);
        Assert.Equal($"{PresentationTexts.ExportSongsZipName}.zip", name);
        Dictionary<string, byte[]> entryMap = ReadZip(bytes);
        Assert.Equal(["Same.mp3", "Same (2).mp3", "Other.flac"], entryMap.Keys);
        Assert.Equal(first.ToByteArray(), entryMap["Same.mp3"]);
        Assert.Equal(second.ToByteArray(), entryMap["Same (2).mp3"]);
        Assert.Equal(third.ToByteArray(), entryMap["Other.flac"]);
        Assert.Equal(3, result.SucceededCount);
        Assert.Empty(result.FailedIDList);
    }

    [Fact]
    public async Task SeveralSongs_WithAFolderPattern_MakeFoldersInTheZip()
    {
        _setting.SongExportPattern = "{artist}/{album}/{title}";
        Guid first = await AddSong("One", "A", "X");
        Guid second = await AddSong("Two", "A", "X");
        Guid third = await AddSong("Three", "B", null);

        await _service.ExportSongList([first, second, third], _progress);

        Assert.Equal(["A/X/One.mp3", "A/X/Two.mp3", $"B/{PresentationTexts.ExportUnknownAlbum}/Three.mp3"], ReadZip(Assert.Single(_saver.SavedList).Bytes).Keys);
    }

    [Fact]
    public async Task SeveralSongs_ShowProgress_OnceForEachSong_AndEndIt()
    {
        List<Guid> idList = [await AddSong("A"), await AddSong("B"), await AddSong("C")];

        await _service.ExportSongList(idList, _progress);

        Assert.Equal(1, _progress.BeginCount);
        Assert.Equal(3, _progress.LastTotal);
        Assert.Equal([1, 2, 3], _progress.ReportList);
        Assert.True(_progress.IsDisposed);
    }

    [Fact]
    public async Task ASongThatFails_IsSkippedAndCounted_TheRestAreZipped()
    {
        Guid bad = await AddSong("Bad");
        Guid good = await AddSong("Good");
        Func<Guid, Task<ApiFileResponse>> ok = _api.TaggedFileHandler;
        _api.TaggedFileHandler = id => id == bad ? throw new ApiException(HttpStatusCode.NotFound, "The media file was not found.") : ok(id);

        BulkResult result = await _service.ExportSongList([bad, good], _progress);

        Assert.Equal(["Good.mp3"], ReadZip(Assert.Single(_saver.SavedList).Bytes).Keys);
        Assert.Equal(1, result.SucceededCount);
        Assert.Equal([bad], result.FailedIDList);
        Assert.Equal("The media file was not found.", result.Message);
    }

    [Fact]
    public async Task EverySongFails_NoZip_NoSaveDialog_NoTempFile()
    {
        int before = TempFileCount;
        Guid first = await AddSong("First");
        Guid second = await AddSong("Second");
        _api.TaggedFileHandler = _ => throw new ApiException(HttpStatusCode.InternalServerError, "Broken.");

        BulkResult result = await _service.ExportSongList([first, second], _progress);

        Assert.Empty(_saver.AskedList);
        Assert.Equal(0, result.SucceededCount);
        Assert.Equal([first, second], result.FailedIDList);
        Assert.Equal(before, TempFileCount);
    }

    [Fact]
    public async Task TheSaveDialogCancelled_IsNoFailure_AndNoTempFileIsLeft()
    {
        int before = TempFileCount;
        Guid first = await AddSong("First");
        Guid second = await AddSong("Second");
        _saver.AnswerList.Add(false);

        BulkResult result = await _service.ExportSongList([first, second], _progress);

        Assert.Single(_saver.AskedList);
        Assert.Empty(_saver.SavedList);
        Assert.Equal(0, result.SucceededCount);
        Assert.Empty(result.FailedIDList);
        Assert.Null(result.Message);
        Assert.Equal(before, TempFileCount);
    }

    [Fact]
    public async Task OneSongWhenTheSaveDialogIsCancelled_IsNoFailure()
    {
        Guid id = await AddSong("First");
        _saver.AnswerList.Add(false);

        BulkResult result = await _service.ExportSongList([id], _progress);

        Assert.Equal(0, result.SucceededCount);
        Assert.Empty(result.FailedIDList);
    }

    [Fact]
    public async Task OneSongThatFails_IsReportedAsFailed_AndNothingIsSaved()
    {
        Guid id = await AddSong("First");
        _api.TaggedFileHandler = _ => throw new ApiException(HttpStatusCode.NotFound, "The media file was not found.");

        BulkResult result = await _service.ExportSongList([id], _progress);

        Assert.Empty(_saver.AskedList);
        Assert.Equal([id], result.FailedIDList);
        Assert.Equal("The media file was not found.", result.Message);
    }

    [Fact]
    public async Task TheUserCancellingTheExport_StopsIt_SavesNothing_AndLeavesNoTempFile()
    {
        int before = TempFileCount;
        List<Guid> idList = [await AddSong("A"), await AddSong("B"), await AddSong("C")];
        _progress.CancelAfterReport = 1;

        BulkResult result = await _service.ExportSongList(idList, _progress);

        Assert.Empty(_saver.AskedList);
        Assert.Equal(0, result.SucceededCount);
        Assert.Empty(result.FailedIDList);
        Assert.Equal([1], _progress.ReportList);
        Assert.Single(_api.TaggedFileRequestList);
        Assert.True(_progress.IsDisposed);
        Assert.Equal(before, TempFileCount);
    }

    [Fact]
    public async Task Offline_IsRefusedWithTheReason_AndNothingIsAsked()
    {
        _sync.IsOffline = true;
        Guid id = await AddSong("First");

        BulkResult result = await _service.ExportSongList([id], _progress);

        Assert.Empty(_saver.AskedList);
        Assert.Empty(_api.TaggedFileRequestList);
        Assert.Equal(PresentationTexts.ActionMessageOffline, result.Message);
        Assert.Equal([id], result.FailedIDList);
    }

    [Fact]
    public async Task NoItems_DoNothing()
    {
        _sync.IsOffline = true;

        BulkResult songs = await _service.ExportSongList([], _progress);
        BulkResult lyrics = await _service.ExportLyricsList([], _progress);

        Assert.Equal((0, 0), (songs.SucceededCount, songs.FailedIDList.Count));
        Assert.Equal((0, 0), (lyrics.SucceededCount, lyrics.FailedIDList.Count));
        Assert.Empty(_saver.AskedList);
    }

    #endregion -- Songs --

    #region -- Lyrics --

    [Fact]
    public async Task OneLyrics_TimedIsLrcWithHeaders_NamedByThePattern()
    {
        _setting.LyricsExportPattern = "{artist} - {title}";
        Guid id = AddLyrics("Song", "[00:01.00]one", true, "Artist", "Album");

        BulkResult result = await _service.ExportLyricsList([id], _progress);

        (string name, byte[] bytes) = Assert.Single(_saver.SavedList);
        Assert.Equal("Artist - Song.lrc", name);
        Assert.Equal("[ti:Song]\n[ar:Artist]\n[al:Album]\n[00:01.00]one", Encoding.UTF8.GetString(bytes));
        Assert.Equal(1, result.SucceededCount);
    }

    [Fact]
    public async Task OneLyrics_Plain_IsTxtWithTheTextAsItIs()
    {
        Guid id = AddLyrics("Song", "just words", false, "Artist");

        await _service.ExportLyricsList([id], _progress);

        (string name, byte[] bytes) = Assert.Single(_saver.SavedList);
        Assert.Equal("Artist - Song.txt", name);
        Assert.Equal("just words", Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task TheLyricsFile_HasNoByteOrderMark()
    {
        Guid id = AddLyrics("Song", "[00:01.00]é", true);

        await _service.ExportLyricsList([id], _progress);

        byte[] bytes = Assert.Single(_saver.SavedList).Bytes;
        Assert.NotEqual(0xEF, bytes[0]);
    }

    [Fact]
    public async Task SeveralLyrics_AreOneZip_WithHeadersAdded_AndNamesNumbered()
    {
        Guid first = AddLyrics("Song", "[00:01.00]one", true, "Artist");
        Guid second = AddLyrics("Song", "words", false, "Artist");
        Guid third = AddLyrics("Other", "[00:02.00]two", true, "Artist");

        BulkResult result = await _service.ExportLyricsList([first, second, third], _progress);

        (string name, byte[] bytes) = Assert.Single(_saver.SavedList);
        Assert.Equal($"{PresentationTexts.ExportLyricsZipName}.zip", name);
        Dictionary<string, byte[]> entryMap = ReadZip(bytes);
        Assert.Equal(["Artist - Song.lrc", "Artist - Song.txt", "Artist - Other.lrc"], entryMap.Keys);
        Assert.StartsWith("[ti:Song]", Encoding.UTF8.GetString(entryMap["Artist - Song.lrc"]));
        Assert.Equal("words", Encoding.UTF8.GetString(entryMap["Artist - Song.txt"]));
        Assert.Equal(3, result.SucceededCount);
    }

    [Fact]
    public async Task SeveralLyrics_WithTheSameNameAndKind_AreNumbered()
    {
        Guid first = AddLyrics("Song", "[00:01.00]one", true, "A");
        Guid second = AddLyrics("song", "[00:02.00]two", true, "A", "Other album");

        await _service.ExportLyricsList([first, second], _progress);

        Assert.Equal(["A - Song.lrc", "A - song (2).lrc"], ReadZip(Assert.Single(_saver.SavedList).Bytes).Keys);
    }

    [Fact]
    public async Task ALyricsThatFails_IsSkippedAndCounted()
    {
        Guid good = AddLyrics("Good", "x", false);
        Guid bad = Guid.CreateVersion7();
        Func<Guid, ResponseLyricsSource> previous = _api.LyricsSourceHandler;
        _api.LyricsSourceHandler = id => id == bad ? throw new ApiException(HttpStatusCode.NotFound, "The lyrics were not found.") : previous(id);

        BulkResult result = await _service.ExportLyricsList([bad, good], _progress);

        Assert.Equal(1, result.SucceededCount);
        Assert.Equal([bad], result.FailedIDList);
        Assert.Equal("The lyrics were not found.", result.Message);
    }

    #endregion -- Lyrics --

    // Shows no progress, but records what it is asked and lets a test cancel the export once a number of items are done.
    private sealed class RecordingExportProgress : IExportProgress
    {
        private readonly CancellationTokenSource _source = new();

        public int BeginCount { get; private set; }
        public int LastTotal { get; private set; }
        public List<int> ReportList { get; } = [];
        public bool IsDisposed { get; private set; }

        // Cancels the export when this many items have been reported done.
        public int? CancelAfterReport { get; set; }

        public IExportProgressSession Begin(int total)
        {
            BeginCount++;
            LastTotal = total;

            return new Session(this);
        }

        private sealed class Session(RecordingExportProgress owner) : IExportProgressSession
        {
            public CancellationToken Token => owner._source.Token;

            public void Report(int done)
            {
                owner.ReportList.Add(done);
                if (done == owner.CancelAfterReport) owner._source.Cancel();
            }

            public void Dispose()
            {
                owner.IsDisposed = true;
            }
        }
    }
}
