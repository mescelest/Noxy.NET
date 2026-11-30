using System.Net;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class UploadServiceTest
{
    private readonly FakeApiClient _api = new();
    private readonly FakeSyncService _sync = new();
    private readonly FakeMetadataStore _storeMetadata = new();
    private readonly FakeDelay _delay = new();
    private readonly UploadService _service;
    private readonly List<UploadBatchResult> _completedList = [];

    public UploadServiceTest()
    {
        _service = new(_api, _sync, _storeMetadata, _delay);
        _service.BatchCompleted += _completedList.Add;
    }

    private static UploadFile File(string name)
    {
        return new(name, "audio/mpeg", () => new MemoryStream());
    }

    private static ResponseMediaFile Media(string title)
    {
        return new() { ID = Guid.CreateVersion7(), Title = title, ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow };
    }

    private static ResponseUploadResult Succeeded(Guid jobID, ResponseMediaFile media)
    {
        return new() { JobID = jobID, Title = media.Title, Succeeded = true, Media = media };
    }

    private static ResponseUploadResult Failed(Guid jobID, string title, UploadFailureReasonEnum? reason)
    {
        return new() { JobID = jobID, Title = title, Succeeded = false, Reason = reason };
    }

    private ResponseMediaFile Report(int index, string title)
    {
        ResponseMediaFile media = Media(title);
        _sync.RaiseUploadResult(Succeeded(_api.UploadCallList[index].JobID, media));

        return media;
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "Timed out waiting for the condition.");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    // Turns the file away with the server's "too many requests" the given number of times, then accepts it.
    private void LimitFile(string name, int times, TimeSpan? retryAfter)
    {
        int turnedAway = 0;
        _api.UploadHandler = fileName =>
        {
            if (fileName == name && turnedAway++ < times) throw new ApiException(HttpStatusCode.TooManyRequests, "Too many requests.", retryAfter);

            return new() { JobID = Guid.NewGuid() };
        };
    }

    #region -- Rate limit --

    [Fact]
    public async Task Upload_AFileTurnedAwayForTheRateLimit_WaitsForTheTimeTheServerNamed_AndIsSentAgain()
    {
        LimitFile("b", 1, TimeSpan.FromSeconds(10));

        await _service.Upload([File("a"), File("b"), File("c")]);

        Assert.Equal([TimeSpan.FromSeconds(10)], _delay.DelayList);
        Assert.Equal(["a", "b", "c"], _api.UploadCallList.Select(x => x.FileName));
    }

    [Fact]
    public async Task Upload_AFileTurnedAwayWithNoTimeNamed_WaitsAMinute()
    {
        LimitFile("a", 1, null);

        await _service.Upload([File("a")]);

        Assert.Equal([TimeSpan.FromSeconds(60)], _delay.DelayList);
    }

    [Fact]
    public async Task Upload_ATimeTheServerNamedThatIsTooLong_IsCutShort()
    {
        LimitFile("a", 1, TimeSpan.FromHours(3));

        await _service.Upload([File("a")]);

        Assert.Equal([TimeSpan.FromMinutes(5)], _delay.DelayList);
    }

    [Fact]
    public async Task Upload_AFileThatIsTurnedAwayEveryTime_GivesUpAfterThreeRetries_AndFailsOnlyThatFile()
    {
        LimitFile("b", int.MaxValue, TimeSpan.FromSeconds(5));

        await _service.Upload([File("a"), File("b"), File("c")]);
        Report(0, "a");
        Report(1, "c");

        Assert.Equal(3, _delay.DelayList.Count);
        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(2, result.SucceededCount);
        Assert.Equal(["b"], result.FailureList.Select(x => x.Name));
    }

    #endregion -- Rate limit --

    #region -- Cancel --

    [Fact]
    public async Task Cancel_WithNothingUploading_DoesNothing()
    {
        _service.Cancel();

        Assert.Null(_service.Progress);
        Assert.Empty(_completedList);
    }

    [Fact]
    public async Task Cancel_StopsTheFilesThatAreNotSentYet_AndCountsThemAsCancelled()
    {
        _api.UploadHandler = name =>
        {
            if (name == "a") _service.Cancel();

            return new() { JobID = Guid.NewGuid() };
        };

        await _service.Upload([File("a"), File("b"), File("c")]);
        Report(0, "a");

        Assert.Equal(["a"], _api.UploadCallList.Select(x => x.FileName));
        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(1, result.SucceededCount);
        Assert.Equal(2, result.CancelledCount);
        Assert.Empty(result.FailureList);
        Assert.Null(_service.Progress);
    }

    [Fact]
    public async Task Cancel_AbortsTheFileThatIsBeingSent()
    {
        TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _api.UploadGate = gate;

        Task upload = _service.Upload([File("a"), File("b")]);
        await WaitUntil(() => _api.UploadStartedCount == 1);
        _service.Cancel();
        await upload.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Empty(_api.UploadCallList);
        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(2, result.CancelledCount);
        Assert.Empty(result.FailureList);
        Assert.Null(_service.Progress);
    }

    [Fact]
    public async Task Cancel_EndsTheWaitForTheServer()
    {
        _delay.IsManual = true;
        LimitFile("a", int.MaxValue, TimeSpan.FromSeconds(30));

        Task upload = _service.Upload([File("a"), File("b")]);
        await WaitUntil(() => _delay.PendingCount == 1);
        _service.Cancel();
        await upload.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(2, result.CancelledCount);
        Assert.Empty(result.FailureList);
        Assert.Null(_service.Progress);
    }

    [Fact]
    public async Task Cancel_ThenANewUpload_IsNotCancelled()
    {
        _api.UploadHandler = name =>
        {
            if (name == "a") _service.Cancel();

            return new() { JobID = Guid.NewGuid() };
        };
        await _service.Upload([File("a"), File("b")]);
        _api.UploadHandler = _ => new() { JobID = Guid.NewGuid() };

        await _service.Upload([File("c")]);

        Assert.Equal(["a", "c"], _api.UploadCallList.Select(x => x.FileName));
    }

    #endregion -- Cancel --

    #region -- Progress --

    [Fact]
    public async Task Progress_IsNullWhenNothingIsUploading()
    {
        Assert.Null(_service.Progress);

        await _service.Upload([File("a")]);
        Report(0, "a");

        Assert.Null(_service.Progress);
    }

    [Fact]
    public async Task Progress_CountsTheFilesThatHaveAnAnswer_AndTheFailedOnes()
    {
        await _service.Upload([File("a"), File("b"), File("c")]);

        Assert.Equal(new(3, 0, 0, null), _service.Progress);

        Report(0, "a");
        Assert.Equal(new(3, 1, 0, null), _service.Progress);

        _sync.RaiseUploadResult(Failed(_api.UploadCallList[1].JobID, "b", UploadFailureReasonEnum.Unknown));
        Assert.Equal(new(3, 2, 1, null), _service.Progress);

        Report(2, "c");
        Assert.Null(_service.Progress);
    }

    [Fact]
    public async Task Progress_AFileThatCouldNotBeSent_IsDoneAndFailed()
    {
        _api.UploadHandler = _ => throw new ApiException(HttpStatusCode.BadRequest, "No.");

        await _service.Upload([File("a"), File("b")]);

        Assert.Null(_service.Progress);
        Assert.Equal(2, Assert.Single(_completedList).FailureList.Count);
    }

    [Fact]
    public async Task Progress_WhileWaitingForTheServer_SaysUntilWhen_AndIsRaisedWhenTheWaitStartsAndEnds()
    {
        _delay.IsManual = true;
        LimitFile("a", 1, TimeSpan.FromSeconds(30));
        int raisedCount = 0;
        _service.ProgressChanged += () => raisedCount++;

        Task upload = _service.Upload([File("a")]);
        await WaitUntil(() => _delay.PendingCount == 1);

        UploadProgress? waiting = _service.Progress;
        Assert.NotNull(waiting?.WaitingUntil);
        Assert.InRange(waiting.WaitingUntil.Value, DateTime.UtcNow.AddSeconds(25), DateTime.UtcNow.AddSeconds(35));

        _delay.ReleaseAll();
        await upload;

        Assert.Null(_service.Progress?.WaitingUntil);
        Assert.True(raisedCount >= 3);
    }

    #endregion -- Progress --

    #region -- Sending --

    [Fact]
    public async Task Upload_SendsEveryFileInTheOrderGiven_WithItsNameAndContentType()
    {
        await _service.Upload([File("a.mp3"), File("b.mp3"), File("c.mp3")]);

        Assert.Equal(["a.mp3", "b.mp3", "c.mp3"], _api.UploadCallList.Select(x => x.FileName));
        Assert.All(_api.UploadCallList, x => Assert.Equal("audio/mpeg", x.ContentType));
    }


    [Fact]
    public async Task Upload_SendsTheFirstFile_WhileTheRestAreStillBeingRead()
    {
        bool firstWasSent = false;
        bool firstWasSentBeforeTheLastWasRead = false;

        UploadFile Picked(string name, Action? onRead = null) => new(name, "audio/mpeg", () =>
        {
            onRead?.Invoke();
            return new MemoryStream([1]);
        });

        _api.UploadHandler = name =>
        {
            if (name == "a") firstWasSent = true;

            return new() { JobID = Guid.NewGuid() };
        };

        // Reading the last file waits (a moment at most) for the first to be sent: when every file had to be read first, it never is.
        await _service.Upload([Picked("a"), Picked("b"), Picked("c", () => firstWasSentBeforeTheLastWasRead = SpinWait.SpinUntil(() => firstWasSent, TimeSpan.FromSeconds(5)))]);

        Assert.True(firstWasSentBeforeTheLastWasRead);
        Assert.Equal(["a", "b", "c"], _api.UploadCallList.Select(x => x.FileName));
    }

    [Fact]
    public async Task Upload_SendsTheBytesOfEachFile()
    {
        await _service.Upload([new("a", "audio/mpeg", () => new MemoryStream([1, 2, 3])), new("b", "audio/mpeg", () => new MemoryStream([4, 5]))]);

        Assert.Equal([[1, 2, 3], [4, 5]], _api.UploadContentList);
    }

    [Fact]
    public async Task Upload_WhenAPickedFileCannotBeRead_ReportsIt_AndSendsTheRest()
    {
        UploadFile broken = new("b", "audio/mpeg", () => throw new IOException("The file is gone."));

        await _service.Upload([File("a"), broken, File("c")]);
        Report(0, "a");
        Report(1, "c");

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(2, result.SucceededCount);
        UploadFailure failure = Assert.Single(result.FailureList);
        Assert.Equal("b", failure.Name);
        Assert.Equal(["a", "c"], _api.UploadCallList.Select(x => x.FileName));
    }

    [Fact]
    public async Task Upload_WhenASendFailsUnexpectedly_ReportsIt_AndSendsTheRest()
    {
        _api.UploadHandler = name => name == "b" ? throw new IOException("The connection was reset.") : new() { JobID = Guid.NewGuid() };

        await _service.Upload([File("a"), File("b"), File("c")]);
        Report(0, "a");
        Report(1, "c");

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(2, result.SucceededCount);
        Assert.Equal("b", Assert.Single(result.FailureList).Name);
    }

    [Fact]
    public async Task Upload_RemovesItsTemporaryFiles_WhenDone()
    {
        string pattern = $"{PresentationConstants.UploadStagingFolderPrefix}*";
        int before = Directory.GetDirectories(Path.GetTempPath(), pattern).Length;

        await _service.Upload([File("a"), File("b")]);

        Assert.Equal(before, Directory.GetDirectories(Path.GetTempPath(), pattern).Length);
    }

    [Fact]
    public async Task Upload_OfNoFiles_SendsNothing_AndReportsNothing()
    {
        List<int> startedList = [];
        _service.Started += startedList.Add;

        await _service.Upload([]);

        Assert.Empty(_api.UploadCallList);
        Assert.Empty(_completedList);
        Assert.Empty(startedList);
    }

    [Fact]
    public async Task Upload_SaysItStarted_WithTheNumberOfFiles_BeforeTheFirstSend()
    {
        List<(int Count, int Sent)> startedList = [];
        _service.Started += count => startedList.Add((count, _api.UploadCallList.Count));

        await _service.Upload([File("a.mp3"), File("b.mp3")]);

        Assert.Equal([(2, 0)], startedList);
    }

    [Fact]
    public async Task Upload_DoesNotReportTheBatch_UntilTheServerHasAnsweredForEveryFile()
    {
        await _service.Upload([File("a.mp3"), File("b.mp3")]);
        Report(0, "a");

        Assert.Empty(_completedList);

        Report(1, "b");

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(2, result.SucceededCount);
        Assert.Empty(result.FailureList);
        Assert.Null(result.PlaylistID);
    }

    [Fact]
    public async Task FilesTheLibraryAlreadyHolds_AreCountedApart_NeitherAsAddedNorAsFailures()
    {
        await _service.Upload([File("a.mp3"), File("b.mp3"), File("c.mp3"), File("d.mp3"), File("e.mp3")]);
        Report(0, "a");
        _sync.RaiseUploadResult(Failed(_api.UploadCallList[1].JobID, "b", UploadFailureReasonEnum.Duplicate));
        Report(2, "c");
        _sync.RaiseUploadResult(Failed(_api.UploadCallList[3].JobID, "d", UploadFailureReasonEnum.Duplicate));
        Report(4, "e");

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(3, result.SucceededCount);
        Assert.Equal(2, result.DuplicateCount);
        Assert.Empty(result.FailureList);
    }

    #endregion

    #region -- Failures --

    [Fact]
    public async Task AFileTheServerRefuses_IsAFailureWithTheServersTitle_AndTheRestStillGo()
    {
        _api.UploadHandler = name => name == "big.mp3" ? throw new ApiException(HttpStatusCode.RequestEntityTooLarge, "The file is too big.") : new() { JobID = Guid.NewGuid() };

        await _service.Upload([File("big.mp3"), File("ok.mp3")]);
        Report(0, "ok");

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(1, result.SucceededCount);
        UploadFailure failure = Assert.Single(result.FailureList);
        Assert.Equal(("big.mp3", "The file is too big."), (failure.Name, failure.Message));
    }

    [Fact]
    public async Task WhenTheServerCannotBeReached_EveryFileFails_WithTheOfflineSentence_AndTheBatchEnds()
    {
        _api.UploadHandler = _ => throw new HttpRequestException("down");

        await _service.Upload([File("a.mp3"), File("b.mp3")]);

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(0, result.SucceededCount);
        Assert.Equal(["a.mp3", "b.mp3"], result.FailureList.Select(x => x.Name));
        Assert.All(result.FailureList, x => Assert.Equal(PresentationTexts.ActionMessageOffline, x.Message));
    }

    // The texts come from the resource file, which an attribute cannot hold.
    public static TheoryData<UploadFailureReasonEnum?, string> ReasonCaseList => new()
    {
        { UploadFailureReasonEnum.LibraryFull, PresentationTexts.UploadMessageLibraryFull },
        { UploadFailureReasonEnum.FileMissing, PresentationTexts.UploadMessageFileMissing },
        { UploadFailureReasonEnum.Unknown, PresentationTexts.UploadMessageUnknown },
        { null, PresentationTexts.UploadMessageUnknown }
    };

    [Theory]
    [MemberData(nameof(ReasonCaseList))]
    public async Task AFileTheServerLaterRejects_FailsWithTheReasonInWords(UploadFailureReasonEnum? reason, string expected)
    {
        await _service.Upload([File("a.mp3")]);

        _sync.RaiseUploadResult(Failed(_api.UploadCallList[0].JobID, "A song", reason));

        UploadFailure failure = Assert.Single(Assert.Single(_completedList).FailureList);
        Assert.Equal(("A song", expected), (failure.Name, failure.Message));
    }

    #endregion

    #region -- Results --

    [Fact]
    public async Task ARunThatIsReportedBeforeTheAnswerToTheRequestReaches_IsStillCounted()
    {
        _api.UploadHandler = _ =>
        {
            Guid jobID = Guid.NewGuid();
            _sync.RaiseUploadResult(Succeeded(jobID, Media("fast")));

            return new() { JobID = jobID };
        };

        await _service.Upload([File("fast.mp3")]);

        Assert.Equal(1, Assert.Single(_completedList).SucceededCount);
    }

    [Fact]
    public async Task AResultForAnotherDevicesUpload_IsIgnored()
    {
        await _service.Upload([File("a.mp3")]);

        _sync.RaiseUploadResult(Succeeded(Guid.NewGuid(), Media("theirs")));

        Assert.Empty(_completedList);
    }

    [Fact]
    public async Task AResultForAnotherDevicesUpload_ArrivingMidUpload_DoesNotStayAroundToBeMistaken()
    {
        Guid foreign = Guid.NewGuid();
        _api.UploadHandler = _ =>
        {
            _sync.RaiseUploadResult(Succeeded(foreign, Media("theirs")));

            return new() { JobID = Guid.NewGuid() };
        };
        await _service.Upload([File("a.mp3")]);

        _api.UploadHandler = _ => new() { JobID = foreign };
        await _service.Upload([File("b.mp3")]);

        Assert.Empty(_completedList);
    }

    #endregion

    #region -- To a playlist --

    [Fact]
    public async Task AnUploadToAPlaylist_AddsEachStoredFileToIt_AndReportsThePlaylist()
    {
        Guid playlistID = Guid.NewGuid();
        await _service.Upload([File("a.mp3"), File("b.mp3")], playlistID);

        ResponseMediaFile first = Report(0, "a");
        ResponseMediaFile second = Report(1, "b");

        Assert.Equal([playlistID, playlistID], _api.AddEntryCallList.Select(x => x.PlaylistID));
        Assert.Equal([first.ID, second.ID], _api.AddEntryCallList.SelectMany(x => x.Request.MediaFileIDList));
        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal((playlistID, 2), (result.PlaylistID, result.SucceededCount));
    }

    private async Task<Guid> AddPlaylist(bool allowDuplicates, params Guid[] mediaFileIDList)
    {
        Guid playlistID = Guid.NewGuid();
        List<ResponsePlaylistEntry> entryList = [];
        foreach (Guid mediaFileID in mediaFileIDList) entryList.Add(new() { ID = Guid.NewGuid(), MediaFileID = mediaFileID, Position = entryList.Count, MediaFile = Media("held") });

        await _storeMetadata.SavePlaylistDetail(new()
        {
            ID = playlistID, Name = "List", AllowDuplicates = allowDuplicates, EntryCount = entryList.Count, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow, TimeLastPlayed = null, EntryList = entryList
        });

        return playlistID;
    }

    // The server's answer for a file the library already holds: it names that file.
    private void ReportDuplicate(int index, ResponseMediaFile existing)
    {
        _sync.RaiseUploadResult(new() { JobID = _api.UploadCallList[index].JobID, Title = existing.Title, Succeeded = false, Reason = UploadFailureReasonEnum.Duplicate, Media = existing });
    }

    [Fact]
    public async Task AFileTheLibraryAlreadyHolds_SentToAPlaylist_GoesIntoThePlaylistAndNotIntoTheLibraryAgain()
    {
        ResponseMediaFile existing = Media("held");
        Guid playlistID = await AddPlaylist(true);
        await _service.Upload([File("new.mp3"), File("held.mp3")], playlistID);

        ResponseMediaFile added = Report(0, "new");
        ReportDuplicate(1, existing);

        Assert.Equal([added.ID, existing.ID], _api.AddEntryCallList.SelectMany(x => x.Request.MediaFileIDList));
        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal((1, 1, 1), (result.SucceededCount, result.DuplicateCount, result.ExistingAddedCount));
        Assert.Empty(result.FailureList);
    }

    [Fact]
    public async Task AFileTheLibraryAlreadyHolds_SentToAPlaylistThatAlreadyHasItAndTakesNoDuplicates_IsLeftOutWithAReason()
    {
        ResponseMediaFile existing = Media("held");
        Guid playlistID = await AddPlaylist(false, existing.ID);
        await _service.Upload([File("held.mp3")], playlistID);

        ReportDuplicate(0, existing);

        Assert.Empty(_api.AddEntryCallList);
        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal((0, 0, 0), (result.SucceededCount, result.DuplicateCount, result.ExistingAddedCount));
        Assert.Equal(PresentationTexts.UploadMessageAlreadyInPlaylist, Assert.Single(result.FailureList).Message);
    }

    [Fact]
    public async Task AFileTheLibraryAlreadyHolds_SentToAPlaylistThatTakesDuplicates_IsAddedEvenIfTheListHasIt()
    {
        ResponseMediaFile existing = Media("held");
        Guid playlistID = await AddPlaylist(true, existing.ID);
        await _service.Upload([File("held.mp3")], playlistID);

        ReportDuplicate(0, existing);

        Assert.Equal([existing.ID], _api.AddEntryCallList.SelectMany(x => x.Request.MediaFileIDList));
        Assert.Equal(1, Assert.Single(_completedList).ExistingAddedCount);
    }

    [Fact]
    public async Task AnUploadToTheLibrary_AddsNothingToAnyPlaylist()
    {
        await _service.Upload([File("a.mp3")]);

        Report(0, "a");

        Assert.Empty(_api.AddEntryCallList);
    }

    [Fact]
    public async Task AFileThatIsStoredButCannotBeAddedToThePlaylist_IsAFailureThatSaysItIsInTheLibrary()
    {
        _api.AddEntryFailure = new ApiException(HttpStatusCode.NotFound, "Not found.");
        await _service.Upload([File("a.mp3")], Guid.NewGuid());

        Report(0, "A song");

        UploadBatchResult result = Assert.Single(_completedList);
        Assert.Equal(0, result.SucceededCount);
        UploadFailure failure = Assert.Single(result.FailureList);
        Assert.Equal(("A song", PresentationTexts.UploadMessageNotAddedToPlaylist), (failure.Name, failure.Message));
    }

    [Fact]
    public async Task AFileThatIsRejected_IsNotAddedToThePlaylist()
    {
        await _service.Upload([File("a.mp3")], Guid.NewGuid());

        _sync.RaiseUploadResult(Failed(_api.UploadCallList[0].JobID, "A song", UploadFailureReasonEnum.LibraryFull));

        Assert.Empty(_api.AddEntryCallList);
        Assert.Single(Assert.Single(_completedList).FailureList);
    }

    #endregion
}
