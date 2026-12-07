using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class NameListExtensionTest
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("a", "a")]
    [InlineData("a; b", "a & b")]
    [InlineData("a; b; c; d", "a, b, c & d")]
    public void ToNameText_ListsWithCommas_AndAnAmpersandBeforeTheLast(string? stored, string shown)
    {
        Assert.Equal(shown, stored.ToNameText());
    }
}
