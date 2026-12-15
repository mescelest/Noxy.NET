using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The tabs of the library page: the word of each in the address, and the title.
public class LibraryTabTest
{
    [Theory]
    [InlineData(LibraryTabEnum.Colors, "colors", "Colors")]
    [InlineData(LibraryTabEnum.Blocks, "blocks", "Blocks")]
    [InlineData(LibraryTabEnum.Groups, "groups", "Groups")]
    [InlineData(LibraryTabEnum.Filters, "filters", "Filters")]
    [InlineData(LibraryTabEnum.Trash, "trash", "Trash")]
    public void EachTab_HasASegmentAndATitle_AndTheSegmentIsReadBackAsTheTab(LibraryTabEnum tab, string segment, string title)
    {
        Assert.Equal(segment, LibraryTab.SegmentOf(tab));
        Assert.Equal(title, LibraryTab.TitleOf(tab));
        Assert.Equal(tab, LibraryTab.Of(segment));
        Assert.True(LibraryTab.IsTab(segment));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nonsense")]
    public void Of_NoTabOrAnUnknownOne_IsTheFirst(string? segment)
    {
        Assert.Equal(LibraryTabEnum.Colors, LibraryTab.Of(segment));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nonsense")]
    public void IsTab_NoTabOrAnUnknownOne_IsFalse(string? segment)
    {
        Assert.False(LibraryTab.IsTab(segment));
    }

    [Fact]
    public void Of_IgnoresTheCaseOfTheSegment()
    {
        Assert.Equal(LibraryTabEnum.Groups, LibraryTab.Of("Groups"));
        Assert.True(LibraryTab.IsTab("TRASH"));
    }

    [Fact]
    public void All_ListsTheTabsInTheOrderTheyAreShown()
    {
        Assert.Equal([LibraryTabEnum.Colors, LibraryTabEnum.Blocks, LibraryTabEnum.Groups, LibraryTabEnum.Filters, LibraryTabEnum.Trash], LibraryTab.All);
    }
}
