using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The sub-tabs over the colors of the library, and how the address names them.
public class ColorTabTest
{
    [Theory]
    [InlineData("text", ColorTabEnum.Text)]
    [InlineData("TEXT", ColorTabEnum.Text)]
    [InlineData("border", ColorTabEnum.Border)]
    [InlineData("background", ColorTabEnum.Background)]
    [InlineData("foo", ColorTabEnum.All)]
    [InlineData("", ColorTabEnum.All)]
    [InlineData(null, ColorTabEnum.All)]
    public void Of_ReadsTheSegment_AndOpensAllForAnythingElse(string? segment, ColorTabEnum expected)
    {
        Assert.Equal(expected, ColorTab.Of(segment));
    }

    [Fact]
    public void SegmentOf_IsReadBackAsTheSameTab()
    {
        Assert.Equal(4, ColorTab.All.Count);
        Assert.All(ColorTab.All, tab => Assert.Equal(tab, ColorTab.Of(ColorTab.SegmentOf(tab))));
    }

    [Fact]
    public void TypeOf_AllHasNoType_AndTheOthersTheirOwn()
    {
        Assert.Null(ColorTab.TypeOf(ColorTabEnum.All));
        Assert.Equal(FilterColorTypeEnum.Text, ColorTab.TypeOf(ColorTabEnum.Text));
        Assert.Equal(FilterColorTypeEnum.Border, ColorTab.TypeOf(ColorTabEnum.Border));
        Assert.Equal(FilterColorTypeEnum.Background, ColorTab.TypeOf(ColorTabEnum.Background));
    }
}
