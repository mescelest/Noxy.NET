using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class GenreSuggestionServiceTest
{
    private static readonly MetadataItem Rock = new(Guid.CreateVersion7(), "Rock", 1);
    private static readonly MetadataItem Pop = new(Guid.CreateVersion7(), "Pop", 1);

    private readonly FakeApiClient _api = new();
    private readonly GenreSuggestionService _service;

    public GenreSuggestionServiceTest()
    {
        _service = new(_api, new MetadataActionService(_api));
    }

    private static SongEdit EditWithRock()
    {
        return new(MediaFileFactory.Create(title: "Song", genreIDList: [Rock.ID]));
    }

    [Fact]
    public async Task GetList_LeavesOutWhatTheSongHas_IgnoringCase()
    {
        _api.GenreSuggestionList = ["rock", "pop", "soft rock"];

        Assert.Equal(["pop", "soft rock"], await _service.GetList(EditWithRock(), [Rock, Pop]));
    }

    [Fact]
    public async Task Add_AGenreTheUserHas_ChoosesIt_WithoutMakingAnother()
    {
        SongEdit edit = EditWithRock();

        await _service.Add(edit, ["pop"], [Rock, Pop]);

        Assert.Equal([Rock.ID, Pop.ID], edit.Model(MetadataKindEnum.Genre).ChosenIDList());
        Assert.Empty(_api.CreateGenreRequestList);
        Assert.True(edit.IsPending(MetadataKindEnum.Genre));
    }

    [Fact]
    public async Task Add_ANewGenre_MakesItOnce_AndChoosesIt()
    {
        SongEdit edit = EditWithRock();

        await _service.Add(edit, ["soft rock", "Soft Rock"], [Rock]);

        Assert.Equal("soft rock", Assert.Single(_api.CreateGenreRequestList).Name);
        Assert.Equal(2, edit.Model(MetadataKindEnum.Genre).ChosenIDList().Count);
    }

    [Fact]
    public async Task Add_AGenreAlreadyChosen_LeavesItChosen()
    {
        SongEdit edit = EditWithRock();

        await _service.Add(edit, ["rock"], [Rock]);

        Assert.Equal([Rock.ID], edit.Model(MetadataKindEnum.Genre).ChosenIDList());
        Assert.False(edit.IsDirty);
    }
}
