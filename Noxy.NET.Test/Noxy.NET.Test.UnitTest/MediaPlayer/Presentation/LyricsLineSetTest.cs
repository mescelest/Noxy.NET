using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsLineSetTest
{
    private static LyricsLineSet Set(bool isTimed, params (double? Start, string Text)[] lineList)
    {
        return new(new()
        {
            ID = Guid.CreateVersion7(),
            Title = "Song",
            IsTimed = isTimed,
            LineList = [.. lineList.Select(x => new ResponseLyricsLine { StartSeconds = x.Start, Text = x.Text })]
        });
    }

    private static LyricsLineSet Timed() => Set(true, (1.0, "a"), (3.0, "b"), (5.0, "c"));

    [Theory]
    [InlineData(0.0, -1)]
    [InlineData(0.99, -1)]
    [InlineData(1.0, 0)]
    [InlineData(2.9, 0)]
    [InlineData(3.0, 1)]
    [InlineData(4.5, 1)]
    [InlineData(5.0, 2)]
    [InlineData(9999.0, 2)]
    public void CurrentIndexAt_IsTheLastLineThatHasStarted(double seconds, int expected)
    {
        Assert.Equal(expected, Timed().CurrentIndexAt(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void CurrentIndexAt_PlainLyrics_IsNeverALine()
    {
        LyricsLineSet set = Set(false, (null, "one"), (null, "two"));

        Assert.Equal(-1, set.CurrentIndexAt(TimeSpan.FromSeconds(100)));
    }

    [Fact]
    public void CurrentIndexAt_EqualTimes_IsTheLastOfThem()
    {
        LyricsLineSet set = Set(true, (1.0, "a"), (5.0, "b"), (5.0, "c"));

        Assert.Equal(2, set.CurrentIndexAt(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void CurrentIndexAt_SkipsLinesWithNoStart()
    {
        LyricsLineSet set = Set(true, (1.0, "a"), (null, "note"), (3.0, "b"));

        Assert.Equal(0, set.CurrentIndexAt(TimeSpan.FromSeconds(2)));
        Assert.Equal(2, set.CurrentIndexAt(TimeSpan.FromSeconds(4)));
    }

    [Fact]
    public void CurrentIndexAt_NoLines_IsNotALine()
    {
        Assert.Equal(-1, Set(true).CurrentIndexAt(TimeSpan.FromSeconds(4)));
    }

    [Fact]
    public void ItCarriesTheTitleAndTheLines()
    {
        LyricsLineSet set = Timed();

        Assert.Equal("Song", set.Title);
        Assert.True(set.IsTimed);
        Assert.Equal(["a", "b", "c"], set.LineList.Select(x => x.Text));
    }
}
