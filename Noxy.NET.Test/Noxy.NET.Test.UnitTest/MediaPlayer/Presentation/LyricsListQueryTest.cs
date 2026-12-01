using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsListQueryTest
{
    private static ResponseLyrics Row(string title, string? artist = null, string? album = null, bool isTimed = false, int songCount = 0) => new()
    {
        ID = Guid.NewGuid(), Title = title, Artist = artist, Album = album, IsTimed = isTimed, SongCount = songCount, TimeModified = DateTime.UnixEpoch
    };

    private static readonly List<ResponseLyrics> RowList =
    [
        Row("Beta", "Zed", "Oak", true, 2),
        Row("alpha", "Amy", null, false, 0),
        Row("Gamma", "Bob", "Pine", true, 5)
    ];

    private static IEnumerable<string> Titles(LyricsListQuery query) => query.Apply(RowList).Select(x => x.Title);

    [Fact]
    public void Default_SortsByTitle_IgnoringCase()
    {
        Assert.Equal(["alpha", "Beta", "Gamma"], Titles(LyricsListQuery.Default));
    }

    [Fact]
    public void Search_MatchesTitleArtistOrAlbum_IgnoringCase()
    {
        Assert.Equal(["alpha"], Titles(LyricsListQuery.Default.WithSearch("AMY")));
        Assert.Equal(["Gamma"], Titles(LyricsListQuery.Default.WithSearch("pine")));
        Assert.Equal(["Beta"], Titles(LyricsListQuery.Default.WithSearch("et")));
        Assert.Empty(Titles(LyricsListQuery.Default.WithSearch("nothing")));
    }

    [Fact]
    public void Search_OfOnlySpaces_ShowsEverything()
    {
        Assert.Equal(3, LyricsListQuery.Default.WithSearch("  ").Apply(RowList).Count);
    }

    [Theory]
    [InlineData(LyricsColumnEnum.Artist, new[] { "alpha", "Gamma", "Beta" })]
    [InlineData(LyricsColumnEnum.Album, new[] { "alpha", "Beta", "Gamma" })]
    [InlineData(LyricsColumnEnum.Songs, new[] { "alpha", "Beta", "Gamma" })]
    [InlineData(LyricsColumnEnum.Type, new[] { "alpha", "Beta", "Gamma" })]
    public void Sort_OrdersByTheColumn(LyricsColumnEnum column, string[] expected)
    {
        Assert.Equal(expected, Titles(new LyricsListQuery(string.Empty, column, false)));
    }

    [Fact]
    public void Descending_ReversesTheColumn()
    {
        Assert.Equal(["Gamma", "Beta", "alpha"], Titles(new(string.Empty, LyricsColumnEnum.Songs, true)));
    }

    [Fact]
    public void ToggleSort_FlipsTheSameColumn_AndStartsAnotherAscending()
    {
        LyricsListQuery flipped = LyricsListQuery.Default.ToggleSort(LyricsColumnEnum.Title);
        Assert.Equal((LyricsColumnEnum.Title, true), (flipped.Sort, flipped.Descending));

        LyricsListQuery other = flipped.ToggleSort(LyricsColumnEnum.Artist);
        Assert.Equal((LyricsColumnEnum.Artist, false), (other.Sort, other.Descending));
    }
}
