using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsSongChoiceTest
{
    private static ResponseMediaFile Song(string title, string? artist = null, string? album = null)
    {
        return MediaFileFactory.Create(title, artist, album, id: Guid.CreateVersion7());
    }

    [Fact]
    public void ShownList_ListsTheSongsAlreadyCoupledFirst_ThenTheRestByTitle()
    {
        var charlie = Song("Charlie");
        var alpha = Song("alpha");
        var bravo = Song("Bravo");
        var delta = Song("Delta");

        LyricsSongChoice choice = new([charlie, alpha, bravo, delta], [delta.ID, charlie.ID], 10);

        Assert.Equal(["Charlie", "Delta", "alpha", "Bravo"], choice.ShownList.Select(x => x.Title));
    }

    [Fact]
    public void Search_MatchesTitleArtistAndAlbum_IgnoringCaseAndSurroundingSpaces()
    {
        var byTitle = Song("Moonlight");
        var byArtist = Song("Other", "The Moon Band");
        var byAlbum = Song("Another", null, "Dark MOON");
        var none = Song("Sun");
        LyricsSongChoice choice = new([byTitle, byArtist, byAlbum, none], [], 10);

        choice.Search = "  moon ";

        Assert.Equal(3, choice.ShownList.Count);
        Assert.DoesNotContain(choice.ShownList, x => x.ID == none.ID);
    }

    [Fact]
    public void Search_Blank_ShowsEverything()
    {
        LyricsSongChoice choice = new([Song("A"), Song("B")], [], 10);

        choice.Search = "   ";

        Assert.Equal(2, choice.ShownList.Count);
    }

    [Fact]
    public void Toggle_TicksUpToTheLimit_AndRefusesBeyondIt()
    {
        var one = Song("One");
        var two = Song("Two");
        var three = Song("Three");
        LyricsSongChoice choice = new([one, two, three], [], 2);

        Assert.True(choice.Toggle(one.ID));
        Assert.True(choice.Toggle(two.ID));
        Assert.False(choice.Toggle(three.ID));

        Assert.Equal(2, choice.TickedCount);
        Assert.False(choice.IsTicked(three.ID));
        Assert.False(choice.CanTickMore);
    }

    [Fact]
    public void Toggle_UntickingAlwaysWorks_AndMakesRoom()
    {
        var one = Song("One");
        var two = Song("Two");
        LyricsSongChoice choice = new([one, two], [one.ID], 1);

        Assert.True(choice.Toggle(one.ID));
        Assert.True(choice.CanTickMore);
        Assert.True(choice.Toggle(two.ID));
        Assert.Equal([two.ID], choice.TickedList);
    }

    [Fact]
    public void MoreCoupledSongsThanTheLimit_AreKept_AndCanOnlyBeUnticked()
    {
        List<ResponseMediaFile> songList = [Song("A"), Song("B"), Song("C")];
        var extra = Song("D");
        LyricsSongChoice choice = new([.. songList, extra], [.. songList.Select(x => x.ID)], 2);

        Assert.Equal(3, choice.TickedCount);
        Assert.False(choice.Toggle(extra.ID));
        Assert.True(choice.Toggle(songList[0].ID));
        Assert.False(choice.Toggle(extra.ID));
        Assert.True(choice.Toggle(songList[1].ID));
        Assert.True(choice.Toggle(extra.ID));
    }

    [Fact]
    public void ACoupledSongThatIsNotInTheLibrary_IsNotTicked()
    {
        var song = Song("A");

        LyricsSongChoice choice = new([song], [song.ID, Guid.CreateVersion7()], 10);

        Assert.Equal([song.ID], choice.TickedList);
    }

    [Fact]
    public void ShownList_StopsAtTheMaximum_AndSaysHowManyMoreMatch()
    {
        List<ResponseMediaFile> songList = [.. Enumerable.Range(0, LyricsSongChoice.MaxShown + 5).Select(x => Song($"Song {x:D4}"))];
        LyricsSongChoice choice = new(songList, [], 10);

        Assert.Equal(LyricsSongChoice.MaxShown, choice.ShownList.Count);
        Assert.Equal(5, choice.HiddenCount);

        choice.Search = "Song 0003";
        Assert.Single(choice.ShownList);
        Assert.Equal(0, choice.HiddenCount);
    }

    [Fact]
    public void TheOrderIsFixedWhenTheDialogOpens_NotByWhatIsTickedAfterwards()
    {
        var a = Song("A");
        var b = Song("B");
        LyricsSongChoice choice = new([a, b], [], 10);

        choice.Toggle(b.ID);

        Assert.Equal(["A", "B"], choice.ShownList.Select(x => x.Title));
    }
}
