using System.Net;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SongSaveServiceTest
{
    private readonly List<string> _callLog = [];
    private readonly FakeMediaEditService _edit;
    private readonly FakeMetadataActionService _action;
    private readonly SongSaveService _service;

    public SongSaveServiceTest()
    {
        _edit = new(_callLog);
        _action = new(_callLog);
        _service = new(_edit, _action);
    }

    private static SongEdit Edit()
    {
        ResponseMediaFile song = MediaFileFactory.Create(title: "Song", artistIDList: [Guid.CreateVersion7()]);

        return new(song);
    }

    private static void ChangeEverything(SongEdit edit)
    {
        edit.Form.Title = "New";
        edit.Model(MetadataKindEnum.Artist).Toggle(Guid.CreateVersion7());
        edit.Model(MetadataKindEnum.Album).Choose(Guid.CreateVersion7());
        edit.Model(MetadataKindEnum.Genre).Toggle(Guid.CreateVersion7());
    }

    [Fact]
    public async Task Save_WithNoChange_CallsNothing()
    {
        SongSaveResult result = await _service.Save(Edit());

        Assert.True(result.IsSuccess);
        Assert.Empty(_callLog);
    }

    [Fact]
    public async Task Save_FieldsAndRelations_CallsEachOnce_InOrder()
    {
        SongEdit edit = Edit();
        ChangeEverything(edit);

        SongSaveResult result = await _service.Save(edit);

        Assert.True(result.IsSuccess);
        Assert.Equal(["Fields", "Artist", "Album", "Genre"], _callLog);
        MetadataChange change = Assert.Single(_action.ApplyList.Single(x => x.Kind == MetadataKindEnum.Artist).ChangeList);
        Assert.True(change.IsAdd);
        Assert.Equal([edit.Song.ID], change.MediaFileIDList);
    }

    [Fact]
    public async Task Save_OnlyTheChangedParts_AreSent()
    {
        SongEdit edit = Edit();
        edit.Model(MetadataKindEnum.Genre).Toggle(Guid.CreateVersion7());

        await _service.Save(edit);

        Assert.Equal(["Genre"], _callLog);
    }

    [Fact]
    public async Task Save_WhenTheArtistsFail_ReportsArtistOnly_AndStillSavesTheAlbumAndGenres()
    {
        SongEdit edit = Edit();
        ChangeEverything(edit);
        ApiException failure = new(HttpStatusCode.BadRequest, "No.");
        _action.FailureMap[MetadataKindEnum.Artist] = failure;

        SongSaveResult result = await _service.Save(edit);

        Assert.False(result.IsSuccess);
        Assert.Equal([SongSavePartEnum.Artist], result.FailedList);
        Assert.Same(failure, result.FirstException);
        Assert.Equal(["Fields", "Artist", "Album", "Genre"], _callLog);
    }

    [Fact]
    public async Task Save_WhenTheFieldsFail_ReportsFields_AndStillSavesTheRelations()
    {
        SongEdit edit = Edit();
        ChangeEverything(edit);
        _edit.Failure = new HttpRequestException("offline");

        SongSaveResult result = await _service.Save(edit);

        Assert.Equal([SongSavePartEnum.Fields], result.FailedList);
        Assert.Equal(["Fields", "Artist", "Album", "Genre"], _callLog);
    }

    [Fact]
    public async Task Save_ReportsEveryFailedPart_InTheOrderTheyRan()
    {
        SongEdit edit = Edit();
        ChangeEverything(edit);
        _edit.Failure = new HttpRequestException("offline");
        _action.FailureMap[MetadataKindEnum.Genre] = new HttpRequestException("offline");

        SongSaveResult result = await _service.Save(edit);

        Assert.Equal([SongSavePartEnum.Fields, SongSavePartEnum.Genre], result.FailedList);
    }

    [Fact]
    public async Task Save_DoesNotCatchOtherExceptions()
    {
        SongEdit edit = Edit();
        edit.Form.Title = "New";
        _edit.Failure = new InvalidOperationException("bug");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.Save(edit));
    }

    [Fact]
    public async Task Save_WhenTheServerTimesOut_CountsThePartAsFailed_AndStillSavesTheRest()
    {
        SongEdit edit = Edit();
        ChangeEverything(edit);
        _edit.Failure = new TaskCanceledException("timeout");

        SongSaveResult result = await _service.Save(edit);

        Assert.Equal([SongSavePartEnum.Fields], result.FailedList);
        Assert.Equal(["Fields", "Artist", "Album", "Genre"], _callLog);
    }
}
