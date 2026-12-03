using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SongEditTest
{
    private static readonly Guid Artist = Guid.CreateVersion7();
    private static readonly Guid Genre = Guid.CreateVersion7();

    private static SongEdit Edit()
    {
        return new(MediaFileFactory.Create(title: "Song", year: 2000, artistIDList: [Artist], genreIDList: [Genre]));
    }

    [Fact]
    public void IsDirty_IsFalseForANewEdit()
    {
        SongEdit edit = Edit();

        Assert.False(edit.IsDirty);
        foreach (MetadataKindEnum kind in Enum.GetValues<MetadataKindEnum>()) Assert.False(edit.IsPending(kind));
    }

    [Fact]
    public void IsDirty_IsTrueForAChangedField_AndFalseAgainWhenChangedBack()
    {
        SongEdit edit = Edit();

        edit.Form.Title = "Other";
        Assert.True(edit.IsDirty);

        edit.Form.Title = "Song";
        Assert.False(edit.IsDirty);
    }

    [Fact]
    public void IsDirty_IsTrueForAPendingRelationAlone()
    {
        SongEdit edit = Edit();

        edit.Model(MetadataKindEnum.Genre).Toggle(Guid.CreateVersion7());

        Assert.True(edit.IsDirty);
        Assert.True(edit.IsPending(MetadataKindEnum.Genre));
        Assert.False(edit.IsPending(MetadataKindEnum.Artist));
    }

    [Fact]
    public void SetModel_ReplacesThePendingChoiceOfThatKind()
    {
        SongEdit edit = Edit();
        MetadataSetModel chosen = edit.Model(MetadataKindEnum.Artist).Clone();
        chosen.Toggle(Artist);

        edit.SetModel(MetadataKindEnum.Artist, chosen);

        Assert.Same(chosen, edit.Model(MetadataKindEnum.Artist));
        Assert.True(edit.IsPending(MetadataKindEnum.Artist));
    }

    [Fact]
    public void ModelsAreBuiltForTheSongAndTheRightKind()
    {
        ResponseMediaFile song = MediaFileFactory.Create(artistIDList: [Artist]);
        SongEdit edit = new(song);

        Assert.Equal([Artist], edit.Model(MetadataKindEnum.Artist).ChosenIDList());
        Assert.Empty(edit.Model(MetadataKindEnum.Album).ChosenIDList());
        Assert.Same(song, edit.Song);
    }

    [Fact]
    public void ChangedPartList_ListsTheFieldsThenThePendingKinds_InTheOrderTheyAreSaved()
    {
        SongEdit edit = Edit();
        Assert.Empty(edit.ChangedPartList);

        edit.Model(MetadataKindEnum.Genre).Toggle(Guid.CreateVersion7());
        edit.Form.Title = "Other";
        edit.Model(MetadataKindEnum.Artist).Toggle(Guid.CreateVersion7());

        Assert.Equal([SongSavePartEnum.Fields, SongSavePartEnum.Artist, SongSavePartEnum.Genre], edit.ChangedPartList);
    }

    [Fact]
    public void Rebased_KeepsTheChangedPartsThatWereNotSaved_AndTakesEverythingElseFromTheNewSong()
    {
        ResponseMediaFile song = MediaFileFactory.Create(title: "Song", artistIDList: [Artist], genreIDList: [Genre]);
        SongEdit edit = new(song);
        Guid newArtist = Guid.CreateVersion7();
        edit.Form.Title = "Typed";
        edit.Model(MetadataKindEnum.Artist).Toggle(newArtist);
        edit.Model(MetadataKindEnum.Genre).Toggle(Guid.CreateVersion7());

        // The server now has the new title and the genre change; the artist change failed.
        ResponseMediaFile saved = MediaFileFactory.Create(id: song.ID, title: "Typed", artistIDList: [Artist], genreIDList: [Genre, Guid.CreateVersion7()]);
        SongEdit next = edit.Rebased(saved, [SongSavePartEnum.Fields, SongSavePartEnum.Genre]);

        Assert.Same(saved, next.Song);
        Assert.Equal("Typed", next.Form.Title);
        Assert.Equal([SongSavePartEnum.Artist], next.ChangedPartList);
        Assert.Contains(newArtist, next.Model(MetadataKindEnum.Artist).ChosenIDList());
        Assert.False(next.IsPending(MetadataKindEnum.Genre));
    }

    [Fact]
    public void Rebased_WithNothingSaved_KeepsEveryChange_OnTopOfTheNewSong()
    {
        SongEdit edit = Edit();
        edit.Form.Title = "Typed";
        ResponseMediaFile fresh = MediaFileFactory.Create(id: edit.Song.ID, title: "Song", year: 2001);

        SongEdit next = edit.Rebased(fresh, []);

        Assert.Equal("Typed", next.Form.Title);
        Assert.Equal(2001, next.Form.Year);
    }

    [Fact]
    public void Rebased_DropsAChosenRelation_TheNewSongAlreadyHas()
    {
        ResponseMediaFile song = MediaFileFactory.Create(title: "Song", genreIDList: [Genre]);
        SongEdit edit = new(song);
        Guid added = Guid.CreateVersion7();
        edit.Model(MetadataKindEnum.Genre).Toggle(added);

        // The genre went through on the server, the page was told only later.
        ResponseMediaFile saved = MediaFileFactory.Create(id: song.ID, title: "Song", genreIDList: [Genre, added]);
        SongEdit next = edit.Rebased(saved, []);

        Assert.False(next.IsPending(MetadataKindEnum.Genre));
        Assert.False(next.IsDirty);
    }

    [Fact]
    public void Follow_WithNoEditYet_StartsOneOnTheSong()
    {
        ResponseMediaFile song = MediaFileFactory.Create(title: "Song");

        SongEdit edit = SongEdit.Follow(null, song);

        Assert.Same(song, edit.Song);
        Assert.False(edit.IsDirty);
    }

    [Fact]
    public void Follow_WithTheSameSong_KeepsTheEdit()
    {
        SongEdit edit = Edit();
        edit.Form.Title = "Typed";

        Assert.Same(edit, SongEdit.Follow(edit, edit.Song));
    }

    [Fact]
    public void Follow_WithAnotherSong_DropsWhatWasEdited()
    {
        SongEdit edit = Edit();
        edit.Form.Title = "Typed";
        ResponseMediaFile other = MediaFileFactory.Create(title: "Other");

        SongEdit next = SongEdit.Follow(edit, other);

        Assert.Same(other, next.Song);
        Assert.False(next.IsDirty);
    }

    [Fact]
    public void Follow_WithANewerVersionAndNothingEdited_TakesTheNewVersion()
    {
        SongEdit edit = Edit();
        ResponseMediaFile newer = MediaFileFactory.Create(id: edit.Song.ID, title: "Changed elsewhere");

        SongEdit next = SongEdit.Follow(edit, newer);

        Assert.Same(newer, next.Song);
        Assert.Equal("Changed elsewhere", next.Form.Title);
    }

    [Fact]
    public void Follow_WithANewerVersionWhileEditing_KeepsTheEditOnTopOfIt()
    {
        SongEdit edit = Edit();
        edit.Form.Title = "Typed";
        ResponseMediaFile newer = MediaFileFactory.Create(id: edit.Song.ID, title: "Song", year: 1999);

        SongEdit next = SongEdit.Follow(edit, newer);

        Assert.Same(newer, next.Song);
        Assert.Equal("Typed", next.Form.Title);
        Assert.Equal(1999, next.Form.Year);
    }
}
