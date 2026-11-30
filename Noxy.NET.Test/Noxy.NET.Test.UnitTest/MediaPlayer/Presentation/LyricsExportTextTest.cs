using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsExportTextTest
{
    private static ResponseLyricsSource Source(string text, bool isTimed, string title = "Song", string? artist = "Artist", string? album = "Album")
    {
        return new() { ID = Guid.CreateVersion7(), Title = title, Artist = artist, Album = album, IsTimed = isTimed, Text = text };
    }

    [Fact]
    public void Build_TimedWithNoHeaders_GetsTitleArtistAndAlbum_AndIsLrc()
    {
        (string text, string extension) = LyricsExportText.Build(Source("[00:01.00]one\n[00:02.00]two", true));

        Assert.Equal(".lrc", extension);
        Assert.Equal("[ti:Song]\n[ar:Artist]\n[al:Album]\n[00:01.00]one\n[00:02.00]two", text);
    }

    [Fact]
    public void Build_OnlyTheMissingHeadersAreAdded_AndTheOthersStayAsTheyAre()
    {
        (string text, _) = LyricsExportText.Build(Source("[ve:1]\n[ti:Own title]\n[offset:300]\n[00:01.00]one", true, "Record title"));

        Assert.Equal("[ar:Artist]\n[al:Album]\n[ve:1]\n[ti:Own title]\n[offset:300]\n[00:01.00]one", text);
    }

    [Fact]
    public void Build_AnEmptyHeaderCountsAsMissing()
    {
        (string text, _) = LyricsExportText.Build(Source("[ti:]\n[00:01.00]one", true));

        Assert.StartsWith("[ti:Song]\n", text);
    }

    [Fact]
    public void Build_NoArtistOrAlbumInTheRecord_AddsOnlyTheTitle()
    {
        (string text, _) = LyricsExportText.Build(Source("[00:01.00]one", true, artist: null, album: " "));

        Assert.Equal("[ti:Song]\n[00:01.00]one", text);
    }

    [Fact]
    public void Build_TheStampsAndTheWordTimesOfTheText_AreNotRewritten()
    {
        string original = "[00:01.5]<00:01.50>one <00:02.00>word\n\n[00:03.00]two";

        (string text, _) = LyricsExportText.Build(Source(original, true));

        Assert.EndsWith("\n" + original, text);
    }

    [Fact]
    public void Build_PlainText_IsTheTextAsItIs_AndIsTxt()
    {
        (string text, string extension) = LyricsExportText.Build(Source("one\n\ntwo", false));

        Assert.Equal(".txt", extension);
        Assert.Equal("one\n\ntwo", text);
    }

    [Fact]
    public void Build_AValueWithALineBreak_StaysOnOneRow()
    {
        (string text, _) = LyricsExportText.Build(Source("[00:01.00]one", true, "Two\nlines"));

        Assert.StartsWith("[ti:Two lines]\n", text);
    }

    [Fact]
    public void Build_EmptyTimedText_IsJustTheHeaders()
    {
        (string text, string extension) = LyricsExportText.Build(Source("", true));

        Assert.Equal(".lrc", extension);
        Assert.Equal("[ti:Song]\n[ar:Artist]\n[al:Album]", text);
    }
}
