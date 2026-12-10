using Noxy.NET.MusicTool.Models;

namespace Noxy.NET.Test.MusicTool;

public class SongMetadataTest
{
    [Fact]
    public void FromJson_MusicSong()
    {
        SongMetadata song = SongMetadata.FromJson("""{"id":"x","track":"Sexual Healing","title":"Sexual Healing","artists":["Marvin Gaye"],"album":"Midnight Love","release_year":1982,"upload_date":"20150317","track_number":null,"genres":null}""");
        Assert.Equal("Sexual Healing", song.Title);
        Assert.Equal(["Marvin Gaye"], song.ArtistList);
        Assert.Equal("Midnight Love", song.Album);
        Assert.Equal(1982, song.Year);
        Assert.Null(song.TrackNumber);
        Assert.Empty(song.GenreList);
        Assert.Equal("Marvin Gaye - Sexual Healing.mp3", song.FileName);
    }

    [Fact]
    public void FromJson_PlainVideo()
    {
        SongMetadata song = SongMetadata.FromJson("""{"id":"x","title":"A video","uploader":"Someone - Topic","upload_date":"20150317","album":null}""");
        Assert.Equal("A video", song.Title);
        Assert.Equal(["Someone"], song.ArtistList);
        Assert.Null(song.Album);
        Assert.Equal(2015, song.Year);
    }

    [Fact]
    public void FromJson_TrackNumberAndSingleGenre()
    {
        SongMetadata song = SongMetadata.FromJson("""{"id":"x","artist":"A","track_number":4,"genre":"Soul"}""");
        Assert.Equal("x", song.Title);
        Assert.Equal(["A"], song.ArtistList);
        Assert.Equal(4, song.TrackNumber);
        Assert.Equal(["Soul"], song.GenreList);
    }

    [Fact]
    public void FileName_SeveralArtistsAndNone()
    {
        Assert.Equal("A, B - T.mp3", new SongMetadata("T", ["A", "B"], null, null, null, []).FileName);
        Assert.Equal("T.mp3", new SongMetadata("T", [], null, null, null, []).FileName);
    }

    [Theory]
    [InlineData("""a\b/c:d*e?f"g<h>i|j""", "a_b_c_d_e_f_g_h_i_j.mp3")]
    [InlineData("Ends with dots...", "Ends with dots.mp3")]
    [InlineData("CON", "_CON.mp3")]
    public void FileName_NotAllowedByWindows(string title, string expected)
    {
        Assert.Equal(expected, new SongMetadata(title, [], null, null, null, []).FileName);
    }

    [Fact]
    public void FileName_TooLong() => Assert.Equal(new string('a', 180) + ".mp3", new SongMetadata(new('a', 300), [], null, null, null, []).FileName);
}
