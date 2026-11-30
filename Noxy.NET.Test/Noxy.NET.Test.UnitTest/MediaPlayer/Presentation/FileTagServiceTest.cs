using Noxy.NET.MediaPlayer.Application.Models.Metadata;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;
using TagLib;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FileTagServiceTest
{
    private static readonly DateTime First = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Second = new(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly FakeFileStore _storeFile = new();
    private readonly FakeMetadataStore _storeMetadata = new();
    private readonly FakeMediaTagWritingService _writer = new();
    private readonly FakeMediaTagReadingService _reader = new();
    private readonly FakeArtService _art = new();
    private readonly FakeLogger<FileTagService> _logger = new();
    private readonly FileUseService _fileUse = new();
    private readonly FakePlayerService _player = new();
    private readonly FileTagService _service;
    private int _changedCount;

    public FileTagServiceTest()
    {
        _service = new(_storeFile, _storeMetadata, _storeMetadata, _writer, _reader, _art, _fileUse, _player, _logger);
        _service.Changed += () => _changedCount++;
    }

    private static ResponseMediaFile Media(string title, DateTime modified, List<Guid>? artistIDList = null, Guid? albumID = null)
    {
        return new()
        {
            ID = Guid.CreateVersion7(),
            Title = title,
            ContentType = "audio/mpeg",
            SizeBytes = 3,
            TimeCreated = First,
            TimeModified = modified,
            ArtistIDList = artistIDList ?? [],
            AlbumID = albumID
        };
    }

    // A media file in the library with its bytes on the device and no tag time recorded, as right after a download.
    private async Task<ResponseMediaFile> Held(string title = "Media", DateTime? modified = null, List<Guid>? artistIDList = null, DateTime? tagTime = null, Guid? albumID = null)
    {
        ResponseMediaFile media = Media(title, modified ?? First, artistIDList, albumID);
        await _storeMetadata.SaveMediaFile(media);
        _storeFile.Hold(media.ID, [1, 2, 3]);
        await _storeMetadata.SaveFileState(new(media.ID, FileSyncStateEnum.OnDevice, null, tagTime));

        return media;
    }

    // What a file holds when its tags are the metadata of the media file.
    private static MediaTagSet TagsOf(ResponseMediaFile media, params string[] artistNameList)
    {
        return new(media.Title, [.. artistNameList], null, [], [], null, null, null, null, null, null);
    }

    private static void AssertResult(BulkResult result, int succeededCount, List<Guid> failedIDList, string? message)
    {
        Assert.Equal(succeededCount, result.SucceededCount);
        Assert.Equal(failedIDList, result.FailedIDList);
        Assert.Equal(message, result.Message);
    }

    private async Task<FileState?> State(Guid id)
    {
        return (await _storeMetadata.GetFileStateList()).SingleOrDefault(x => x.MediaFileID == id);
    }

    private async Task<Guid> AddArtist(string name)
    {
        Guid id = Guid.CreateVersion7();
        await _storeMetadata.Artist.Save(new() { ID = id, Name = name, MediaFileCount = 1, TimeModified = First });

        return id;
    }

    #region -- Prepare for play --

    [Fact]
    public async Task PrepareForPlay_WhenTheTagsDiffer_WritesThem_AndRecordsTheTimeModified()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = TagsOf(Media("Another title", First));

        await _service.PrepareForPlay(media.ID);

        Assert.Equal(media.Title, Assert.Single(_writer.WriteList).Values.Title);
        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
        Assert.Equal(1, _changedCount);
    }

    [Fact]
    public async Task PrepareForPlay_WhenTheTagsMatch_WritesNothing_ButRecordsTheTimeModified()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = TagsOf(media);

        await _service.PrepareForPlay(media.ID);

        Assert.Empty(_writer.WriteList);
        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
    }

    [Fact]
    public async Task PrepareForPlay_WhenTheFileIsAlreadyUpToDate_ReadsNothing_AndWritesNothing()
    {
        ResponseMediaFile media = await Held(tagTime: First);
        _reader.Result = TagsOf(Media("Another title", First));

        await _service.PrepareForPlay(media.ID);

        Assert.Empty(_writer.WriteList);
        Assert.Equal(0, _changedCount);
    }

    [Fact]
    public async Task PrepareForPlay_WhenTheWriteFails_DoesNotThrow_AndLeavesTheStateAlone()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = TagsOf(Media("Another title", First));
        _writer.Failure = new IOException("The file is locked.");

        await _service.PrepareForPlay(media.ID);

        Assert.Null((await State(media.ID))?.TagTimeModified);
        Assert.Equal(0, _changedCount);
    }

    [Fact]
    public async Task PrepareForPlay_AFileThatNeedsNothing_DoesNotWaitForAWriteInProgress()
    {
        ResponseMediaFile writing = await Held("Writing");
        ResponseMediaFile upToDate = await Held("Up to date", tagTime: First);
        _reader.Result = TagsOf(Media("Another title", First));
        SemaphoreSlim entered = new(0);
        SemaphoreSlim writeGate = new(0);
        _writer.BeforeWrite = _ =>
        {
            entered.Release();
            writeGate.Wait();
        };

        Task update = _service.Update([writing.ID]);
        await entered.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        await _service.PrepareForPlay(upToDate.ID).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        writeGate.Release();
        await update;
    }

    [Fact]
    public async Task PrepareForPlay_AFileThatNeedsAWrite_WaitsForTheFileBeingWritten_NotForTheWholeList()
    {
        ResponseMediaFile first = await Held("First");
        ResponseMediaFile second = await Held("Second");
        ResponseMediaFile third = await Held("Third");
        ResponseMediaFile playing = await Held("Playing");
        _reader.Result = TagsOf(Media("Another title", First));
        SemaphoreSlim entered = new(0);
        SemaphoreSlim writeGate = new(0);
        _writer.BeforeWrite = _ =>
        {
            entered.Release();
            writeGate.Wait();
        };

        Task update = _service.Update([first.ID, second.ID, third.ID]);
        await entered.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Task prepare = _service.PrepareForPlay(playing.ID);

        // The first file is written; the song that is about to play is next, before the second file of the list.
        writeGate.Release();
        await entered.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        writeGate.Release();
        await prepare.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal([first.Title, playing.Title], _writer.WriteList.Select(x => x.Values.Title));

        writeGate.Release(2);
        await update;
    }

    [Fact]
    public async Task PrepareForPlay_NeverAsksThePlayerToLetGoOfTheFile()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = TagsOf(Media("Another title", First));

        await _service.PrepareForPlay(media.ID);

        Assert.Empty(_player.CallList);
    }

    #endregion -- Prepare for play --

    #region -- Check --

    [Fact]
    public async Task CheckFiles_WhenTheTagsMatch_RecordsTheTimeModified_WritesNothing_AndTheFileIsNotOutdated()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = TagsOf(media);

        await _service.CheckFiles();

        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
        Assert.Empty(_writer.WriteList);
        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_WhenTheTagsDiffer_LeavesTheStateAlone_AndTheFileIsOutdated()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = TagsOf(Media("Another title", First));

        await _service.CheckFiles();

        Assert.Equal(new(media.ID, FileSyncStateEnum.OnDevice, null), await State(media.ID));
        Assert.Equal([media.ID], await _service.GetOutdatedIDList());
        Assert.Empty(_writer.WriteList);
    }

    [Fact]
    public async Task CheckFiles_WhenTheFileHasNoReadableTags_TheFileIsOutdated()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = MediaTagSet.Empty;

        await _service.CheckFiles();

        Assert.Equal([media.ID], await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_WhenTheFileCannotBeOpened_LeavesItUnchecked()
    {
        await Held();
        _reader.Failure = new IOException("The file is locked.");

        await _service.CheckFiles();

        Assert.Empty(await _service.GetOutdatedIDList());
        Assert.Equal(0, _changedCount);
    }

    [Fact]
    public async Task CheckFiles_ADifferingFile_IsNotReadAgain_UntilItsTimeModifiedChanges()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = MediaTagSet.Empty;

        await _service.CheckFiles();
        await _service.CheckFiles();

        Assert.Single(_reader.ReadList);

        ResponseMediaFile edited = new() { ID = media.ID, Title = media.Title, ContentType = media.ContentType, SizeBytes = media.SizeBytes, TimeCreated = media.TimeCreated, TimeModified = Second };
        await _storeMetadata.SaveMediaFile(edited);
        await _service.CheckFiles();

        Assert.Equal(2, _reader.ReadList.Count);
    }

    [Fact]
    public async Task CheckFiles_AfterTheMediaFileIsEdited_ChecksAgain_AndAMatchingEditBumpsTheRecord()
    {
        ResponseMediaFile media = await Held(tagTime: First);
        ResponseMediaFile edited = new() { ID = media.ID, Title = media.Title, ContentType = media.ContentType, SizeBytes = media.SizeBytes, TimeCreated = media.TimeCreated, TimeModified = Second };
        await _storeMetadata.SaveMediaFile(edited);
        _reader.Result = TagsOf(edited);

        await _service.CheckFiles();

        Assert.Equal(Second, (await State(media.ID))?.TagTimeModified);
        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_AFileThatIsNotHeld_IsNeverReadOrListed()
    {
        ResponseMediaFile media = Media("Missing", First);
        await _storeMetadata.SaveMediaFile(media);
        await _storeMetadata.SaveFileState(new(media.ID, FileSyncStateEnum.OnDevice, null));
        ResponseMediaFile downloading = Media("Downloading", First);
        await _storeMetadata.SaveMediaFile(downloading);
        _storeFile.Hold(downloading.ID, [1]);
        await _storeMetadata.SaveFileState(new(downloading.ID, FileSyncStateEnum.Downloading, null));

        await _service.CheckFiles();

        Assert.Empty(_reader.ReadList);
        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_AFileThatLeftTheDevice_IsReadAgainWhenItComesBack()
    {
        ResponseMediaFile media = await Held();
        _reader.Result = MediaTagSet.Empty;
        await _service.CheckFiles();

        await _storeMetadata.SaveFileState(new(media.ID, FileSyncStateEnum.Downloading, null));
        await _service.CheckFiles();
        await _storeMetadata.SaveFileState(new(media.ID, FileSyncStateEnum.OnDevice, null));
        _reader.Result = TagsOf(media);
        await _service.CheckFiles();

        Assert.Equal(2, _reader.ReadList.Count);
        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task GetOutdatedIDList_DoesNotListAFileThatWasNotChecked()
    {
        await Held();

        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_RaisesChangedOnlyWhenSomethingChanged()
    {
        await Held();
        _reader.Result = MediaTagSet.Empty;

        await _service.CheckFiles();
        await _service.CheckFiles();

        Assert.Equal(1, _changedCount);
    }

    [Fact]
    public async Task CheckFiles_WhenAnArtistIsNotInTheLocalListYet_SkipsTheFile_AndChecksItOnceTheListHasIt()
    {
        Guid artistID = Guid.CreateVersion7();
        ResponseMediaFile media = await Held(artistIDList: [artistID]);
        _reader.Result = TagsOf(media, "Someone");

        await _service.CheckFiles();

        Assert.Empty(_reader.ReadList);
        Assert.Empty(await _service.GetOutdatedIDList());

        await _storeMetadata.Artist.Save(new() { ID = artistID, Name = "Someone", MediaFileCount = 1, TimeModified = First });
        await _service.CheckFiles();

        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
    }

    #endregion

    #region -- Cover --

    private static readonly byte[] Cover = [0xFF, 0xD8, 7, 7, 7];

    // An album the library lists, with a picture the device can give (or, with null, one that says it has a picture it cannot give now).
    private async Task<Guid> AddAlbum(byte[]? picture, bool hasPicture = true)
    {
        Guid id = Guid.CreateVersion7();
        await _storeMetadata.Album.Save(new() { ID = id, Title = "Album", ArtistIDList = [], MediaFileCount = 1, TimeModified = First, TimeArtModified = hasPicture ? First : null });
        if (picture is not null) _art.PictureMap[id] = picture;

        return id;
    }

    [Fact]
    public async Task CheckFiles_AFileWithAnotherCover_IsOutOfDate()
    {
        Guid album = await AddAlbum(Cover);
        ResponseMediaFile media = await Held(albumID: album);
        _reader.Result = TagsOf(media) with { Picture = [1, 2, 3] };

        await _service.CheckFiles();

        Assert.Equal([media.ID], await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_AFileWithNoCover_IsOutOfDate()
    {
        Guid album = await AddAlbum(Cover);
        ResponseMediaFile media = await Held(albumID: album);
        _reader.Result = TagsOf(media);

        await _service.CheckFiles();

        Assert.Equal([media.ID], await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_AFileWithTheAlbumCover_MatchesAndRecordsTheTime()
    {
        Guid album = await AddAlbum(Cover);
        ResponseMediaFile media = await Held(albumID: album);
        _reader.Result = TagsOf(media) with { Picture = Cover };

        await _service.CheckFiles();

        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_AnAlbumWithNoPicture_IsNotFlaggedForItsCover()
    {
        Guid album = await AddAlbum(null, hasPicture: false);
        ResponseMediaFile media = await Held(albumID: album);
        _reader.Result = TagsOf(media) with { Picture = [1, 2, 3] };

        await _service.CheckFiles();

        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
        Assert.Empty(_art.RequestList);
    }

    [Fact]
    public async Task CheckFiles_WhenThePictureCannotBeHad_LeavesTheFileUnchecked()
    {
        Guid album = await AddAlbum(null);
        ResponseMediaFile media = await Held(albumID: album);
        _reader.Result = TagsOf(media) with { Picture = [1, 2, 3] };

        await _service.CheckFiles();

        Assert.Null((await State(media.ID))?.TagTimeModified);
        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task CheckFiles_ThreeFilesOfOneAlbum_AskForThePictureOnce()
    {
        Guid album = await AddAlbum(Cover);
        foreach (string title in new[] { "A", "B", "C" })
        {
            ResponseMediaFile media = await Held(title, albumID: album);
            _reader.Result = TagsOf(media) with { Picture = Cover };
        }

        await _service.CheckFiles();

        Assert.Single(_art.RequestList);
    }

    [Fact]
    public async Task Update_PassesTheAlbumPictureToTheWriter()
    {
        Guid album = await AddAlbum(Cover);
        ResponseMediaFile media = await Held("Song", albumID: album);

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 1, [], null);
        Assert.Equal(Cover, Assert.Single(_writer.PictureList));
    }

    [Fact]
    public async Task Update_AnAlbumWithNoPicture_PassesNoPicture()
    {
        Guid album = await AddAlbum(null, hasPicture: false);
        ResponseMediaFile media = await Held("Song", albumID: album);

        await _service.Update([media.ID]);

        Assert.Null(Assert.Single(_writer.PictureList));
    }

    [Fact]
    public async Task Update_WhenThePictureCannotBeHad_FailsTheFile_AndWritesNothing()
    {
        Guid album = await AddAlbum(null);
        ResponseMediaFile media = await Held("Song", albumID: album);

        BulkResult result = await _service.Update([media.ID]);

        Assert.Equal([media.ID], result.FailedIDList);
        Assert.Empty(_writer.WriteList);
        Assert.Null((await State(media.ID))?.TagTimeModified);
    }

    #endregion

    #region -- Write --

    [Fact]
    public async Task Update_WritesTheValuesOfTheMediaFile_AndRecordsItsTimeModified()
    {
        Guid artistID = await AddArtist("Someone");
        ResponseMediaFile media = await Held("Song", artistIDList: [artistID]);

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 1, [], null);
        MediaTagValues values = Assert.Single(_writer.WriteList).Values;
        Assert.Equal("Song", values.Title);
        Assert.Equal(["Someone"], values.ArtistNameList);
        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
    }

    [Fact]
    public async Task Update_WritesTheArtistsInTheOrderOfTheSongsIDList_NotAlphabetically()
    {
        Guid zed = await AddArtist("Zed");
        Guid abe = await AddArtist("Abe");
        ResponseMediaFile media = await Held("Song", artistIDList: [zed, abe]);

        await _service.Update([media.ID]);

        Assert.Equal(["Zed", "Abe"], Assert.Single(_writer.WriteList).Values.ArtistNameList);
    }

    [Fact]
    public async Task Update_LeavesTheStateOnDevice_AndTheFileHeld()
    {
        ResponseMediaFile media = await Held();

        await _service.Update([media.ID]);

        Assert.Equal(FileSyncStateEnum.OnDevice, (await State(media.ID))?.State);
        Assert.NotNull(await _storeFile.GetPath(media.ID));
    }

    [Fact]
    public async Task Update_ASongNotOnDevice_IsSkipped_AndReported()
    {
        ResponseMediaFile media = Media("Missing", First);
        await _storeMetadata.SaveMediaFile(media);

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 0, [media.ID], PresentationTexts.ActionMessageNotOnDevice);
        Assert.Empty(_writer.WriteList);
    }

    [Fact]
    public async Task Update_WhenTheWriteThrowsIOException_LeavesFileAndState_ThenALaterCallWritesIt()
    {
        ResponseMediaFile media = await Held();
        _writer.Failure = new IOException("The file is locked.");

        BulkResult failed = await _service.Update([media.ID]);

        AssertResult(failed, 0, [media.ID], PresentationTexts.ActionMessageUpdateFileFailed);
        Assert.Equal(new(media.ID, FileSyncStateEnum.OnDevice, null), await State(media.ID));
        Assert.Equal([1, 2, 3], _storeFile.ReadPath(await _storeFile.GetPath(media.ID) ?? string.Empty));

        _writer.Failure = null;
        BulkResult written = await _service.Update([media.ID]);

        Assert.Equal(1, written.SucceededCount);
        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
    }

    [Fact]
    public async Task Update_WhenTheTaggerCannotReadTheFile_ContinuesWithTheRest_AndReportsTheFailed()
    {
        ResponseMediaFile broken = await Held("Broken");
        ResponseMediaFile fine = await Held("Fine");
        int calls = 0;
        _writer.BeforeWrite = _ =>
        {
            if (calls++ == 0) throw new CorruptFileException("Not audio.");
        };

        BulkResult result = await _service.Update([broken.ID, fine.ID]);

        AssertResult(result, 1, [broken.ID], PresentationTexts.ActionMessageUpdateFileFailed);
        Assert.Null((await State(broken.ID))?.TagTimeModified);
        Assert.Equal(fine.TimeModified, (await State(fine.ID))?.TagTimeModified);
    }

    [Fact]
    public async Task Update_WhenTheMediaFileChangesDuringTheWrite_StaysOutdatedAfterTheNextCheck()
    {
        ResponseMediaFile media = await Held();
        ResponseMediaFile edited = new() { ID = media.ID, Title = "Edited", ContentType = media.ContentType, SizeBytes = media.SizeBytes, TimeCreated = media.TimeCreated, TimeModified = Second };
        _writer.BeforeWrite = _ => _storeMetadata.SaveMediaFile(edited).Wait(TestContext.Current.CancellationToken);

        await _service.Update([media.ID]);
        _writer.BeforeWrite = null;
        _reader.Result = TagsOf(media);
        await _service.CheckFiles();

        Assert.Equal(First, (await State(media.ID))?.TagTimeModified);
        Assert.Equal([media.ID], await _service.GetOutdatedIDList());
    }


    [Fact]
    public async Task Update_WhenTheDiskIsFull_ReportsTheDiskFullText()
    {
        ResponseMediaFile media = await Held();
        _writer.Failure = new StorageFullException();

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 0, [media.ID], PresentationTexts.DownloadDiskFull);
    }

    [Fact]
    public async Task Update_RaisesChanged_OnlyAfterASuccessfulWrite()
    {
        ResponseMediaFile media = await Held();
        _writer.Failure = new IOException("The file is locked.");

        await _service.Update([media.ID]);

        Assert.Equal(0, _changedCount);

        _writer.Failure = null;
        await _service.Update([media.ID]);

        Assert.Equal(1, _changedCount);
    }

    [Fact]
    public async Task Update_WhenAnArtistIsNotInTheLocalListYet_ReportsItAndWritesNothing()
    {
        ResponseMediaFile media = await Held(artistIDList: [Guid.CreateVersion7()]);

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 0, [media.ID], PresentationTexts.ActionMessageMetadataNotLoaded);
        Assert.Empty(_writer.WriteList);
    }

    [Fact]
    public async Task Update_WritesAnArtistNameWithASemicolonAsOneArtist()
    {
        Guid artistID = await AddArtist("Foo; Bar");
        ResponseMediaFile media = await Held(artistIDList: [artistID]);

        await _service.Update([media.ID]);

        Assert.Equal(["Foo; Bar"], Assert.Single(_writer.WriteList).Values.ArtistNameList);
    }

    [Fact]
    public async Task UpdateOutdated_WritesOnlyTheOutdatedFiles()
    {
        ResponseMediaFile outdated = await Held("Outdated");
        ResponseMediaFile matching = await Held("Matching");
        await Held("Unchecked", artistIDList: [Guid.CreateVersion7()]);
        _reader.ResultByPath[await _storeFile.GetPath(outdated.ID) ?? string.Empty] = MediaTagSet.Empty;
        _reader.ResultByPath[await _storeFile.GetPath(matching.ID) ?? string.Empty] = TagsOf(matching);
        await _service.CheckFiles();

        BulkResult result = await _service.UpdateOutdated();

        Assert.Equal(1, result.SucceededCount);
        Assert.Equal("Outdated", Assert.Single(_writer.WriteList).Values.Title);
        Assert.Empty(await _service.GetOutdatedIDList());
    }

    [Fact]
    public async Task Update_AndCheckFiles_AtOnce_DoNotTouchTheSameFileConcurrently()
    {
        ResponseMediaFile media = await Held();
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _writer.BeforeWrite = _ =>
        {
            entered.TrySetResult();
            release.Task.Wait(TestContext.Current.CancellationToken);
        };

        Task update = _service.Update([media.ID]);
        await entered.Task;
        Task check = _service.CheckFiles();
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.False(check.IsCompleted);
        Assert.Empty(_reader.ReadList);

        release.SetResult();
        await Task.WhenAll(update, check);
    }

    #endregion

    #region -- In use --

    [Fact]
    public async Task Update_AFileThePlayerUses_IsNotWritten_AndIsReportedAsInUse()
    {
        ResponseMediaFile media = await Held();
        await _fileUse.Use(media.ID);

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 0, [media.ID], PresentationTexts.ActionMessageFileInUse);
        Assert.Empty(_writer.WriteList);
        Assert.Equal(new(media.ID, FileSyncStateEnum.OnDevice, null), await State(media.ID));
    }

    [Fact]
    public async Task Update_APausedFileThePlayerLetsGoOf_IsWritten_AndLoadedAgainAtTheSamePosition()
    {
        ResponseMediaFile media = await Held();
        await _fileUse.Use(media.ID);
        _player.ReleaseResult = TimeSpan.FromSeconds(42);
        _player.OnRelease = () => _fileUse.Use(null);

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 1, [], null);
        Assert.Single(_writer.WriteList);
        Assert.Equal([$"ReleaseForWrite {media.ID}", $"ReloadAfterWrite {media.ID} {TimeSpan.FromSeconds(42)}"], _player.CallList);
    }

    [Fact]
    public async Task Update_APausedFileWhoseWriteFails_IsLoadedAgainAndReportedAsFailed()
    {
        ResponseMediaFile media = await Held();
        await _fileUse.Use(media.ID);
        _player.ReleaseResult = TimeSpan.FromSeconds(7);
        _player.OnRelease = () => _fileUse.Use(null);
        _writer.Failure = new IOException();

        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 0, [media.ID], PresentationTexts.ActionMessageUpdateFileFailed);
        Assert.Contains($"ReloadAfterWrite {media.ID} {TimeSpan.FromSeconds(7)}", _player.CallList);
    }

    [Fact]
    public async Task Update_AFileThePlayerKeeps_NeverReloadsIt()
    {
        ResponseMediaFile media = await Held();
        await _fileUse.Use(media.ID);

        await _service.Update([media.ID]);

        Assert.Equal([$"ReleaseForWrite {media.ID}"], _player.CallList);
    }

    [Fact]
    public async Task Update_AFileThePlayerUses_DoesNotHoldBackTheOthers()
    {
        ResponseMediaFile used = await Held("Used");
        ResponseMediaFile free = await Held("Free");
        await _fileUse.Use(used.ID);

        BulkResult result = await _service.Update([used.ID, free.ID]);

        AssertResult(result, 1, [used.ID], PresentationTexts.ActionMessageFileInUse);
        Assert.Equal("Free", Assert.Single(_writer.WriteList).Values.Title);
    }

    [Fact]
    public async Task Update_AFileThePlayerNoLongerUses_IsWrittenByALaterCall()
    {
        ResponseMediaFile media = await Held();
        await _fileUse.Use(media.ID);
        await _service.Update([media.ID]);

        await _fileUse.Use(null);
        BulkResult result = await _service.Update([media.ID]);

        AssertResult(result, 1, [], null);
        Assert.Equal(media.TimeModified, (await State(media.ID))?.TagTimeModified);
    }

    [Fact]
    public async Task Update_WhileTheFileIsBeingWritten_ThePlayerWaitsForTheWrite()
    {
        ResponseMediaFile media = await Held();
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _writer.BeforeWrite = _ =>
        {
            entered.TrySetResult();
            release.Task.Wait(TestContext.Current.CancellationToken);
        };

        Task update = _service.Update([media.ID]);
        await entered.Task;
        Task use = _fileUse.Use(media.ID);
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.False(use.IsCompleted);

        release.SetResult();
        await update;
        await use.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Update_WhenTheWriteFails_StillLetsThePlayerUseTheFile()
    {
        ResponseMediaFile media = await Held();
        _writer.Failure = new IOException("The file is locked.");
        await _service.Update([media.ID]);

        await _fileUse.Use(media.ID).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    #endregion
}
