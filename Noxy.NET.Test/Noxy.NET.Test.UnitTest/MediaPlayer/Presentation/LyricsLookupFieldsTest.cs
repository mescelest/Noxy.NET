using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsLookupFieldsTest
{
    [Theory]
    [InlineData(true, false, false, "T", null, null)]
    [InlineData(true, true, true, "T", "A", "B")]
    [InlineData(false, true, true, null, "A", null)]
    [InlineData(false, false, false, null, null, null)]
    public void Apply_KeepsOnlyTheTermsThatAreOn(bool isTitle, bool isArtist, bool isAlbum, string? title, string? artist, string? album)
    {
        Assert.Equal(new LyricsLookupTerms(title, artist, album), new LyricsLookupFields(isTitle, isArtist, isAlbum).Apply(new("T", "A", "B")));
    }

    [Fact]
    public void Apply_LeavesNothingToSearchFor_WhenTheOnlyTickedFieldIsBlank()
    {
        Assert.True(LyricsLookupFields.Default.Apply(new(" ", "Artist", "Album")).IsEmpty);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("11")]
    [InlineData("1111")]
    [InlineData("yes")]
    public void Parse_GivesTheDefault_ForAnythingUnreadable(string? text)
    {
        Assert.Equal(new LyricsLookupFields(true, false, false), LyricsLookupFields.Parse(text));
    }

    [Fact]
    public void Parse_ReadsWhatToTextWrote()
    {
        Assert.Equal(new LyricsLookupFields(false, true, true), LyricsLookupFields.Parse(new LyricsLookupFields(false, true, true).ToText()));
    }
}
