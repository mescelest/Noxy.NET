using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsLookupTermsTest
{
    private static ResponseLyricsLookup Candidate => new() { Title = "Africa", Artist = "Toto", Album = "Toto IV", DurationSeconds = 295, IsTimed = true, Text = "[00:01.00]x" };

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(" ", "", false)]
    [InlineData("Song", null, true)]
    [InlineData(null, "Artist", true)]
    public void IsEmpty_IsTrue_OnlyWhenTitleAndArtistAreBothBlank(string? title, string? artist, bool hasTerms)
    {
        Assert.Equal(!hasTerms, new LyricsLookupTerms(title, artist, "Album").IsEmpty);
    }

    [Fact]
    public void None_HasNoTerms_AndIsEmpty()
    {
        Assert.Equal((null, null, null), (LyricsLookupTerms.None.Title, LyricsLookupTerms.None.Artist, LyricsLookupTerms.None.Album));
        Assert.True(LyricsLookupTerms.None.IsEmpty);
    }

    [Fact]
    public void IsEmpty_IsTrue_EvenWithAnAlbum()
    {
        Assert.True(new LyricsLookupTerms(null, null, "Album").IsEmpty);
    }

    [Fact]
    public void Trimmed_TurnsBlankIntoNull_AndTrimsTheRest()
    {
        LyricsLookupTerms trimmed = new LyricsLookupTerms("  Song ", " ", "").Trimmed();

        Assert.Equal(("Song", null, null), (trimmed.Title, trimmed.Artist, trimmed.Album));
    }

    [Fact]
    public void FilledFrom_TakesOnlyTheBlankTerms()
    {
        LyricsLookupTerms filled = new LyricsLookupTerms("My title", null, " ").FilledFrom(Candidate);

        Assert.Equal(("My title", "Toto", "Toto IV"), (filled.Title, filled.Artist, filled.Album));
    }

    [Fact]
    public void FromSong_UsesTheTitleArtistAndAlbumAsTheLibraryShowsThem()
    {
        ResponseMediaFile song = new() { ID = Guid.CreateVersion7(), Title = "Africa", Artist = "Toto", Album = "Toto IV", ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow };

        LyricsLookupTerms terms = LyricsLookupTerms.From(song);

        Assert.Equal(("Africa", "Toto", "Toto IV"), (terms.Title, terms.Artist, terms.Album));
    }

    [Fact]
    public void FromDraft_UsesTheDraftsFields()
    {
        LyricsDraft draft = LyricsDraft.FromText("[ti:Africa]\n[ar:Toto]\n[00:01.00]x");

        LyricsLookupTerms terms = LyricsLookupTerms.From(draft);

        Assert.Equal(("Africa", "Toto", null), (terms.Title, terms.Artist, terms.Album));
    }
}
