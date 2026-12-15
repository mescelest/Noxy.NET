using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What a library item says of where it is used: the count in words, and the kind of what uses it.
public class UsageTextTest
{
    [Theory]
    [InlineData(LibraryItemKindEnum.Color)]
    [InlineData(LibraryItemKindEnum.Block)]
    [InlineData(LibraryItemKindEnum.Group)]
    public void Text_None_SaysNotUsed(LibraryItemKindEnum kind)
    {
        Assert.Equal("Not used", UsageText.Of(kind, 0));
    }

    [Theory]
    [InlineData(LibraryItemKindEnum.Color, "Used in 1 block")]
    [InlineData(LibraryItemKindEnum.Block, "Used in 1 group")]
    [InlineData(LibraryItemKindEnum.Group, "Used in 1 filter")]
    public void Text_One_IsSingular(LibraryItemKindEnum kind, string expected)
    {
        Assert.Equal(expected, UsageText.Of(kind, 1));
    }

    [Theory]
    [InlineData(LibraryItemKindEnum.Block, 3, "Used in 3 groups")]
    [InlineData(LibraryItemKindEnum.Group, 2, "Used in 2 filters")]
    [InlineData(LibraryItemKindEnum.Color, 5, "Used in 5 blocks")]
    public void Text_Many_IsPlural_AndNamesTheKind(LibraryItemKindEnum kind, int count, string expected)
    {
        Assert.Equal(expected, UsageText.Of(kind, count));
    }

    [Fact]
    public void Text_OfAFilter_Throws_BecauseNothingUsesAFilter()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UsageText.Of(LibraryItemKindEnum.Filter, 0));
    }

    [Fact]
    public void Text_OfNoKind_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UsageText.Of((LibraryItemKindEnum)99, 1));
    }

    [Fact]
    public void Text_OfANegativeCount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UsageText.Of(LibraryItemKindEnum.Block, -1));
    }
}
