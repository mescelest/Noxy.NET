using Noxy.NET.MusicTool.Models;

namespace Noxy.NET.Test.MusicTool;

public class SongSelectionTest
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    [InlineData("3", "3")]
    [InlineData("1, 3, 5-8", "1,3,5-8")]
    public void TryParse_Valid(string? text, string? argument)
    {
        Assert.True(SongSelection.TryParse(text, out SongSelection? selection));
        Assert.Equal(argument, selection.Argument);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-2")]
    [InlineData("8-5")]
    [InlineData("1,,2")]
    [InlineData("1,")]
    [InlineData("a")]
    [InlineData("1-2-3")]
    [InlineData("1 2")]
    public void TryParse_Invalid(string text)
    {
        Assert.False(SongSelection.TryParse(text, out _));
    }
}
