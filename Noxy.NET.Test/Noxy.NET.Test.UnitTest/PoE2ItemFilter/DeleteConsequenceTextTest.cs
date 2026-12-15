using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the delete dialog says will happen, so the user knows what a delete costs before it is made.
public class DeleteConsequenceTextTest
{
    [Theory]
    [InlineData(LibraryItemKindEnum.Color)]
    [InlineData(LibraryItemKindEnum.Block)]
    [InlineData(LibraryItemKindEnum.Group)]
    [InlineData(LibraryItemKindEnum.Filter)]
    public void Of_NothingUsesIt_SaysSo(LibraryItemKindEnum kind)
    {
        Assert.Equal("Nothing uses it.", DeleteConsequenceText.Of(kind, 0, 1));
        Assert.Equal("Nothing uses them.", DeleteConsequenceText.Of(kind, 0, 2));
    }

    [Theory]
    [InlineData(1, "1 block will lose this color and use the game's default.")]
    [InlineData(3, "3 blocks will lose this color and use the game's default.")]
    public void Of_AColorInUse_SaysWhatTheBlocksLose(int count, string expected)
    {
        Assert.Equal(expected, DeleteConsequenceText.Of(LibraryItemKindEnum.Color, count, 1));
    }

    [Theory]
    [InlineData(1, "It will be removed from 1 group.")]
    [InlineData(2, "It will be removed from 2 groups.")]
    public void Of_ABlockInUse_SaysTheGroupsItLeaves(int count, string expected)
    {
        Assert.Equal(expected, DeleteConsequenceText.Of(LibraryItemKindEnum.Block, count, 1));
    }

    [Theory]
    [InlineData(1, "It will be removed from 1 filter.")]
    [InlineData(2, "It will be removed from 2 filters.")]
    public void Of_AGroupInUse_SaysTheFiltersItLeaves(int count, string expected)
    {
        Assert.Equal(expected, DeleteConsequenceText.Of(LibraryItemKindEnum.Group, count, 1));
    }

    [Fact]
    public void Of_SeveralItems_SpeakInThePlural()
    {
        Assert.Equal("2 blocks will lose these colors and use the game's default.", DeleteConsequenceText.Of(LibraryItemKindEnum.Color, 2, 3));
        Assert.Equal("They will be removed from 2 groups.", DeleteConsequenceText.Of(LibraryItemKindEnum.Block, 2, 2));
        Assert.Equal("They will be removed from 1 filter.", DeleteConsequenceText.Of(LibraryItemKindEnum.Group, 1, 4));
    }

    [Fact]
    public void Of_AFilterThatSomethingUses_Throws_BecauseNothingUsesAFilter()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DeleteConsequenceText.Of(LibraryItemKindEnum.Filter, 1, 1));
    }

    [Fact]
    public void Of_NoItemsAndNoKindAndNegativeCounts_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DeleteConsequenceText.Of(LibraryItemKindEnum.Block, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => DeleteConsequenceText.Of(LibraryItemKindEnum.Block, -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => DeleteConsequenceText.Of((LibraryItemKindEnum)99, 1, 1));
    }

    [Theory]
    [InlineData(LibraryItemKindEnum.Color, "Red", "Delete Red")]
    [InlineData(LibraryItemKindEnum.Block, "Loud", "Delete Loud")]
    [InlineData(LibraryItemKindEnum.Group, "Currency", "Delete Currency")]
    [InlineData(LibraryItemKindEnum.Filter, "Mapping", "Delete Mapping")]
    public void TitleOf_OneItem_NamesIt(LibraryItemKindEnum kind, string name, string expected)
    {
        Assert.Equal(expected, DeleteConsequenceText.TitleOf(kind, name, 1));
    }

    [Theory]
    [InlineData(LibraryItemKindEnum.Color, "Delete 3 colors")]
    [InlineData(LibraryItemKindEnum.Block, "Delete 3 blocks")]
    [InlineData(LibraryItemKindEnum.Group, "Delete 3 groups")]
    [InlineData(LibraryItemKindEnum.Filter, "Delete 3 filters")]
    public void TitleOf_SeveralItems_CountsThem(LibraryItemKindEnum kind, string expected)
    {
        Assert.Equal(expected, DeleteConsequenceText.TitleOf(kind, "ignored", 3));
    }

    [Fact]
    public void TitleOf_AnEmptyName_SaysUnnamed()
    {
        Assert.Equal("Delete unnamed group", DeleteConsequenceText.TitleOf(LibraryItemKindEnum.Group, " ", 1));
    }
}
