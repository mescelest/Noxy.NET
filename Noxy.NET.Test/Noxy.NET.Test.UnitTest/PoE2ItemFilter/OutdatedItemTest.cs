using Noxy.NET.PoE2ItemFilter.Domain.Models;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Where in a filter the base types the game no longer has are: what the sidebar counts and where its link goes.
public class OutdatedItemTest
{
    private static FilterBlock Block(params BaseType[] baseTypeList) => FilterBlock.Default with { BaseTypeList = [.. baseTypeList] };

    private static FilterGroup Group(params FilterBlock[] blockList) => FilterGroup.Default with { BlockList = blockList };

    [Fact]
    public void ACleanFilter_HasNone()
    {
        Filter filter = new() { GroupList = [Group(Block(Warden), Block())] };

        Assert.Equal(0, filter.OutdatedCount);
        Assert.Null(filter.FirstOutdated());
    }

    [Fact]
    public void ABlockAndAGroup_CountTheirOutdatedItems()
    {
        FilterBlock block = Block(Warden, Old, Relic);

        Assert.Equal(2, block.OutdatedCount);
        Assert.Equal(2, Group(block, Block(Old)).OutdatedCount);
    }

    [Fact]
    public void TheSameItemInTwoBlocks_CountsOnceForTheFilter()
    {
        Filter filter = new() { GroupList = [Group(Block(Old)), Group(Block(Old))] };

        Assert.Equal(1, filter.OutdatedCount);
    }

    [Fact]
    public void FirstOutdated_FollowsTheOrderOfGroupsThenBlocks()
    {
        FilterBlock first = Block(Old);
        FilterGroup clean = Group(Block(Warden));
        FilterGroup affected = Group(Block(Short), first, Block(Relic));
        Filter filter = new() { GroupList = [clean, affected, Group(Block(Relic))] };

        Assert.Equal((affected.ID, first.ID), filter.FirstOutdated());
    }
}
