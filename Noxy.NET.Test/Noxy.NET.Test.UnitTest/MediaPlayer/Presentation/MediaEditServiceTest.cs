using System.Net;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class MediaEditServiceTest
{
    private readonly FakeApiClient _api = new();
    private readonly FakeSyncService _sync = new();
    private readonly MediaEditService _service;

    public MediaEditServiceTest()
    {
        _service = new(_api, _sync);
    }

    private static ResponseMediaFile Media(string? subtitle = null, int? year = null)
    {
        return new()
        {
            ID = Guid.CreateVersion7(), Title = "Title", ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow,
            Subtitle = subtitle, Year = year
        };
    }

    [Fact]
    public async Task Edit_SendsOnlyTheChangedFields_AndAppliesTheAnswer()
    {
        ResponseMediaFile media = Media("Sub", 2000);
        FormModelEditMedia model = FormModelEditMedia.From(media);
        model.Title = "New title";

        await _service.Edit(media, model);

        (Guid id, var request) = Assert.Single(_api.UpdateMediaRequestList);
        Assert.Equal(media.ID, id);
        Assert.Equal("New title", request.Title.Value);
        Assert.False(request.Subtitle.HasValue);
        Assert.False(request.Year.HasValue);
        Assert.Equal([nameof(FakeSyncService.ApplyMediaUpdated)], _sync.CallList);
    }

    [Fact]
    public async Task Edit_WithNothingChanged_MakesNoCall()
    {
        ResponseMediaFile media = Media("Sub", 2000);

        await _service.Edit(media, FormModelEditMedia.From(media));

        Assert.Empty(_api.UpdateMediaRequestList);
        Assert.Empty(_sync.CallList);
    }

    [Fact]
    public async Task Edit_ABlankField_IsSentAsNull_SoTheTagIsCleared()
    {
        ResponseMediaFile media = Media("Sub", 2000);
        FormModelEditMedia model = FormModelEditMedia.From(media);
        model.Subtitle = "";
        model.Year = null;

        await _service.Edit(media, model);

        var request = Assert.Single(_api.UpdateMediaRequestList).Request;
        Assert.True(request.Subtitle.HasValue);
        Assert.Null(request.Subtitle.Value);
        Assert.True(request.Year.HasValue);
        Assert.Null(request.Year.Value);
    }

    [Fact]
    public async Task Edit_TextIsTrimmed_AndSpacesOnlyCountsAsBlank()
    {
        ResponseMediaFile media = Media("Sub");
        FormModelEditMedia model = FormModelEditMedia.From(media);
        model.Title = "  Spaced  ";
        model.Subtitle = "   ";

        await _service.Edit(media, model);

        var request = Assert.Single(_api.UpdateMediaRequestList).Request;
        Assert.Equal("Spaced", request.Title.Value);
        Assert.Null(request.Subtitle.Value);
    }

    [Fact]
    public async Task Edit_NeverSendsArtistAlbumAlbumArtistOrGenre_TheyAreChosenFromTheLibraryNotTyped()
    {
        ResponseMediaFile media = new()
        {
            ID = Guid.CreateVersion7(), Title = "Title", ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow,
            Artist = "A feat. B", Album = "Album", AlbumArtist = "Album artist", Genre = "Rock"
        };
        FormModelEditMedia model = FormModelEditMedia.From(media);
        model.Title = "New";

        await _service.Edit(media, model);

        var request = Assert.Single(_api.UpdateMediaRequestList).Request;
        Assert.False(request.Artist.HasValue);
        Assert.False(request.Album.HasValue);
        Assert.False(request.AlbumArtist.HasValue);
        Assert.False(request.Genre.HasValue);
    }


    [Fact]
    public async Task Edit_WhenTheServerRefuses_Throws_AndAppliesNothing()
    {
        ResponseMediaFile media = Media();
        FormModelEditMedia model = FormModelEditMedia.From(media);
        model.Title = "New";
        _api.WriteFailure = new ApiException(HttpStatusCode.NotFound, "Not found.");

        await Assert.ThrowsAsync<ApiException>(() => _service.Edit(media, model));

        Assert.Empty(_sync.CallList);
    }
}
