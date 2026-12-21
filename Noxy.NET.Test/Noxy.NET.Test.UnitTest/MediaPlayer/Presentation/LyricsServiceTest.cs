using Noxy.NET.MediaPlayer.Application.Requests.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsServiceTest
{
    private readonly FakeApiClient _api = new();
    private readonly FakeSyncService _sync = new();
    private readonly LyricsService _service;

    public LyricsServiceTest()
    {
        _service = new(_api, _sync);
    }

    // The songs' lyrics changed on the server, so this device reads the library again; without that its songs would not know of them.
    [Fact]
    public async Task Upload_OfAStoredFile_ReadsTheLibraryAgain()
    {
        _api.UploadLyricsHandler = _ => [new() { FileName = "a.lrc", Outcome = LyricsUploadOutcomeEnum.Created }];

        await _service.Upload([("a.lrc", [1])]);

        Assert.Equal([nameof(ISyncService.SyncLibrary)], _sync.CallList);
    }

    [Fact]
    public async Task Upload_OfOnlyRefusedFiles_LeavesTheLibraryAlone()
    {
        _api.UploadLyricsHandler = _ => [new() { FileName = "a.lrc", Outcome = LyricsUploadOutcomeEnum.Duplicate }, new() { FileName = "b.lrc", Outcome = LyricsUploadOutcomeEnum.Empty }];

        await _service.Upload([("a.lrc", [1]), ("b.lrc", [2])]);

        Assert.Empty(_sync.CallList);
    }

    [Fact]
    public async Task Delete_ReadsTheLibraryAgain()
    {
        await _service.Delete([Guid.CreateVersion7()]);

        Assert.Equal([nameof(ISyncService.SyncLibrary)], _sync.CallList);
    }

    [Fact]
    public async Task Upload_WhenTheLibraryCannotBeReadAgain_StillReturnsTheResults()
    {
        _api.UploadLyricsHandler = _ => [new() { FileName = "a.lrc", Outcome = LyricsUploadOutcomeEnum.Created }];
        _sync.SyncLibraryException = new HttpRequestException("offline");

        List<ResponseLyricsUpload> result = await _service.Upload([("a.lrc", [1])]);

        Assert.Single(result);
    }

    [Fact]
    public async Task LookUp_WithEmptyTerms_DoesNotCallTheServer()
    {
        List<ResponseLyricsLookup> result = await _service.LookUp(new(" ", null, "Album"));

        Assert.Empty(result);
        Assert.Empty(_api.LyricsLookupCallList);
    }

    [Fact]
    public async Task LookUp_PassesTheTrimmedTermsOn_AndReturnsTheCandidates()
    {
        _api.LyricsLookupAnswer = [new() { Title = "Africa", DurationSeconds = 295, IsTimed = false, Text = "words" }];

        List<ResponseLyricsLookup> result = await _service.LookUp(new(" Africa ", "Toto", ""));

        Assert.Equal("Africa", Assert.Single(result).Title);
        Assert.Equal(("Africa", "Toto", null), Assert.Single(_api.LyricsLookupCallList));
    }

    [Fact]
    public async Task Create_SendsTheRequest_AndReadsTheLibraryAgain()
    {
        RequestCreateLyrics request = new() { Title = "Africa", Text = "words", MediaFileID = Guid.CreateVersion7() };

        ResponseLyrics lyrics = await _service.Create(request);

        Assert.Same(request, Assert.Single(_api.LyricsCreateCallList));
        Assert.Equal("Africa", lyrics.Title);
        Assert.Equal([nameof(ISyncService.SyncLibrary)], _sync.CallList);
    }

    [Fact]
    public async Task Create_WhenTheLibraryCannotBeReadAgain_StillReturnsTheLyrics()
    {
        _sync.SyncLibraryException = new HttpRequestException("offline");

        ResponseLyrics lyrics = await _service.Create(new() { Title = "Africa", Text = "words" });

        Assert.Equal("Africa", lyrics.Title);
    }

    [Fact]
    public async Task GetList_ReturnsWhatTheServerSent()
    {
        _api.LyricsList = [new() { ID = Guid.CreateVersion7(), Title = "Song", IsTimed = false, SongCount = 2, TimeModified = DateTime.UtcNow }];

        Assert.Equal("Song", Assert.Single(await _service.GetList()).Title);
    }

    [Fact]
    public async Task Get_WrapsTheLinesInALineSet()
    {
        Guid id = Guid.CreateVersion7();
        _api.LyricsHandler = _ => new() { ID = id, Title = "Song", IsTimed = true, LineList = [new() { StartSeconds = 2, Text = "x" }] };

        LyricsLineSet set = await _service.Get(id);

        Assert.Equal(0, set.CurrentIndexAt(TimeSpan.FromSeconds(3)));
        Assert.Equal([id], _api.LyricsRequestList);
    }

    [Fact]
    public async Task Upload_SendsTheFiles_AndReturnsTheOutcomes()
    {
        _api.UploadLyricsHandler = fileList => [.. fileList.Select(x => new ResponseLyricsUpload { FileName = x.FileName, Outcome = LyricsUploadOutcomeEnum.Created })];

        List<ResponseLyricsUpload> result = await _service.Upload([("a.lrc", [1, 2]), ("b.lrc", [3])]);

        Assert.Equal(["a.lrc", "b.lrc"], result.Select(x => x.FileName));
        Assert.Equal(["a.lrc", "b.lrc"], Assert.Single(_api.LyricsUploadCallList).Select(x => x.FileName));
    }

    [Fact]
    public async Task Upload_SendsTheReplaceFlag_AndOffByDefault()
    {
        await _service.Upload([("a.lrc", [1])]);
        await _service.Upload([("a.lrc", [1])], true);

        Assert.Equal([false, true], _api.LyricsUploadReplaceList);
    }

    [Fact]
    public async Task Upload_OfOnlyReplacedFiles_LeavesTheLibraryAlone()
    {
        _api.UploadLyricsHandler = _ => [new() { FileName = "a.lrc", Outcome = LyricsUploadOutcomeEnum.Replaced }];

        await _service.Upload([("a.lrc", [1])], true);

        Assert.Empty(_sync.CallList);
    }

    [Fact]
    public async Task SetSongList_SendsTheList_ReadsTheLibraryAgain_AndReturnsTheLyrics()
    {
        Guid id = Guid.CreateVersion7();
        Guid song = Guid.CreateVersion7();
        _api.SetLyricsSongListHandler = (lyricsID, _) => new() { ID = lyricsID, Title = "Song", IsTimed = true, SongCount = 1, TimeModified = DateTime.UtcNow };

        ResponseLyrics answer = await _service.SetSongList(id, [song]);

        Assert.Equal(1, answer.SongCount);
        (Guid sentID, List<Guid> sentList) = Assert.Single(_api.LyricsLinkCallList);
        Assert.Equal(id, sentID);
        Assert.Equal([song], sentList);
        Assert.Equal([nameof(ISyncService.SyncLibrary)], _sync.CallList);
    }

    [Fact]
    public async Task SetSongList_WhenTheLibraryCannotBeReadAgain_StillReturnsTheLyrics()
    {
        _sync.SyncLibraryException = new HttpRequestException("offline");

        ResponseLyrics answer = await _service.SetSongList(Guid.CreateVersion7(), []);

        Assert.NotNull(answer);
    }

    [Fact]
    public async Task GetLimits_ReturnsTheServersLimits()
    {
        _api.LyricsLimits = new() { MaxLinkedSongs = 4 };

        Assert.Equal(4, (await _service.GetLimits()).MaxLinkedSongs);
    }

    [Fact]
    public async Task GetSource_ReturnsTheStoredTextAndFields()
    {
        Guid id = Guid.CreateVersion7();
        _api.LyricsSourceHandler = lyricsID => new() { ID = lyricsID, Title = "Song", Artist = "A", IsTimed = true, Text = "[00:01.00]x" };

        ResponseLyricsSource source = await _service.GetSource(id);

        Assert.Equal((id, "Song", "[00:01.00]x"), (source.ID, source.Title, source.Text));
    }

    [Fact]
    public async Task Update_SendsTheRequest_AndOnlyAReplacingSaveReadsTheLibraryAgain()
    {
        Guid id = Guid.CreateVersion7();

        await _service.Update(id, new() { Title = "A", Text = "x" });
        Assert.Empty(_sync.CallList);

        await _service.Update(id, new() { Title = "A", Text = "x", ReplaceExisting = true });
        Assert.Equal([nameof(ISyncService.SyncLibrary)], _sync.CallList);
        Assert.Equal([false, true], _api.LyricsUpdateCallList.Select(x => x.Request.ReplaceExisting));
    }

    [Fact]
    public async Task Update_AReplacingSaveWhenTheLibraryCannotBeReadAgain_StillReturnsTheLyrics()
    {
        _sync.SyncLibraryException = new HttpRequestException("offline");

        ResponseLyrics answer = await _service.Update(Guid.CreateVersion7(), new() { Title = "A", Text = "x", ReplaceExisting = true });

        Assert.Equal("A", answer.Title);
    }

    [Fact]
    public async Task Upload_NoFiles_MakesNoCall()
    {
        Assert.Empty(await _service.Upload([]));

        Assert.Empty(_api.LyricsUploadCallList);
    }

    [Fact]
    public async Task Delete_SendsTheSet()
    {
        Guid a = Guid.CreateVersion7();
        Guid b = Guid.CreateVersion7();

        await _service.Delete([a, b]);

        Assert.Equal([a, b], Assert.Single(_api.LyricsDeleteCallList));
    }

    [Fact]
    public async Task Delete_NoIDs_MakesNoCall()
    {
        await _service.Delete([]);

        Assert.Empty(_api.LyricsDeleteCallList);
    }

    // The server takes at most 50 files in a request and a progress toast needs something to count: the files go in batches.
    [Fact]
    public async Task Upload_OfManyFiles_SendsBatchesOfTen_AndReturnsTheOutcomesInOrder()
    {
        List<int> sizeList = [];
        _api.UploadLyricsHandler = list =>
        {
            sizeList.Add(list.Count);

            return [.. list.Select(x => new ResponseLyricsUpload { FileName = x.FileName, Outcome = LyricsUploadOutcomeEnum.Created })];
        };
        List<(string FileName, byte[] Content)> fileList = [.. Enumerable.Range(0, 25).Select(x => ($"{x}.lrc", new byte[] { 1 }))];

        List<ResponseLyricsUpload> result = await _service.Upload(fileList);

        Assert.Equal([10, 10, 5], sizeList);
        Assert.Equal(fileList.Select(x => x.FileName), result.Select(x => x.FileName));
    }

    [Fact]
    public async Task Upload_ReportsHowManyFilesHaveAnAnswer_BeforeTheFirstBatchAndAfterEach()
    {
        _api.UploadLyricsHandler = list => [.. list.Select(x => new ResponseLyricsUpload { FileName = x.FileName, Outcome = LyricsUploadOutcomeEnum.Created })];
        List<(string FileName, byte[] Content)> fileList = [.. Enumerable.Range(0, 25).Select(x => ($"{x}.lrc", new byte[] { 1 }))];
        List<(int Done, int Total)> progressList = [];

        await _service.Upload(fileList, false, (done, total) => progressList.Add((done, total)));

        Assert.Equal([(0, 25), (10, 25), (20, 25), (25, 25)], progressList);
    }

    [Fact]
    public async Task Upload_OfManyStoredFiles_ReadsTheLibraryOnce()
    {
        _api.UploadLyricsHandler = list => [.. list.Select(x => new ResponseLyricsUpload { FileName = x.FileName, Outcome = LyricsUploadOutcomeEnum.Created })];

        await _service.Upload([.. Enumerable.Range(0, 25).Select(x => ($"{x}.lrc", new byte[] { 1 }))]);

        Assert.Equal([nameof(ISyncService.SyncLibrary)], _sync.CallList);
    }
}
