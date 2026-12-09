using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The block a group page shows in its editor: the one the address names, or else the first, so the editor is never empty while the group has a block.
public class FilterGroupBlockTest
{
    private static readonly FilterBlock First = FilterBlock.Default with { Name = "First" };
    private static readonly FilterBlock Second = FilterBlock.Default with { Name = "Second" };

    private static FilterGroup GroupOf(params FilterBlock[] blockList) => FilterGroup.Default with { BlockList = blockList };

    [Fact]
    public void BlockOrFirst_NamedBlockOfTheGroup_IsThatBlock()
    {
        Assert.Same(Second, GroupOf(First, Second).BlockOrFirst(Second.ID));
    }

    [Fact]
    public void BlockOrFirst_NoBlockNamed_IsTheFirst()
    {
        Assert.Same(First, GroupOf(First, Second).BlockOrFirst(null));
    }

    [Fact]
    public void BlockOrFirst_BlockOfAnotherGroup_IsTheFirst()
    {
        Assert.Same(First, GroupOf(First, Second).BlockOrFirst(Guid.NewGuid()));
    }

    [Fact]
    public void BlockOrFirst_GroupWithoutBlocks_IsNothing()
    {
        Assert.Null(GroupOf().BlockOrFirst(Guid.NewGuid()));
    }
}
