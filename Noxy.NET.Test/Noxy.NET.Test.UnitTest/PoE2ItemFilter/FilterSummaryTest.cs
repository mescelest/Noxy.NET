using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What a group card and a block row say about a group and its blocks.
public class FilterSummaryTest
{
    private static FilterBlock BlockOf(bool isShow, int ruleCount, int baseTypeCount)
    {
        return FilterBlock.Default with
        {
            IsShow = isShow,
            RuleList = [.. Enumerable.Range(0, ruleCount).Select(_ => FilterRule.Default)],
            BaseTypeList = [.. Enumerable.Range(0, baseTypeCount).Select(i => new BaseType(Guid.NewGuid(), $"Type {i}"))]
        };
    }

    private static ResolvedGroup Group(params FilterBlock[] blockList) => new(new LibraryGroup(), blockList);

    [Fact]
    public void Group_WithNoBlocks_HasAllCountsZero()
    {
        ResolvedGroup group = Group();

        Assert.Equal(0, group.BlockCount);
        Assert.Equal(0, group.RuleCount);
        Assert.Equal(0, group.ShowCount);
        Assert.Equal(0, group.HideCount);
    }

    [Fact]
    public void Block_CountsItsRulesAndBaseTypes()
    {
        FilterBlock block = BlockOf(true, 2, 3);

        Assert.Equal(2, block.RuleCount);
        Assert.Equal(3, block.BaseTypeCount);
    }

    [Fact]
    public void Block_WithNothing_HasZeroCounts()
    {
        FilterBlock block = FilterBlock.Default;

        Assert.Equal(0, block.RuleCount);
        Assert.Equal(0, block.BaseTypeCount);
    }

    [Fact]
    public void Group_SumsRulesOverBlocks()
    {
        ResolvedGroup group = Group(BlockOf(true, 2, 0), BlockOf(false, 5, 1));

        Assert.Equal(7, group.RuleCount);
    }

    [Fact]
    public void Group_SplitsShowAndHide()
    {
        ResolvedGroup group = Group(BlockOf(true, 0, 0), BlockOf(true, 0, 0), BlockOf(true, 0, 0), BlockOf(false, 0, 0));

        Assert.Equal(3, group.ShowCount);
        Assert.Equal(1, group.HideCount);
        Assert.Equal(4, group.BlockCount);
        Assert.Equal(group.BlockCount, group.ShowCount + group.HideCount);
    }
}
