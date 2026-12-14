using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class BlockReducersTest
{
    private static readonly FilterColor Red = new() { Red = 255, Green = 0, Blue = 0 };

    private static readonly FilterBlock First = new()
    {
        Name = "b1",
        BaseTypeList = [Warden, Orb],
        RuleList =
        [
            new FilterRule<FilterColor?> { Keyword = FilterKeywordEnum.SetTextColor, Value = Red },
            FilterRule.FromKeyword(FilterKeywordEnum.PlayAlertSound),
            FilterRule.FromKeyword(FilterKeywordEnum.DisableDropSound)
        ]
    };

    private static readonly FilterBlock Second = new() { Name = "b2" };
    private static readonly FilterBlock Third = new() { Name = "b3" };
    private static readonly FilterGroup Group = new() { Name = "G", BlockList = [First, Second, Third] };
    private static readonly FilterGroup Other = FilterGroup.Default;
    private static readonly FilterState State = new() { Filter = new() { Name = "F", GroupList = [Group, Other] } };

    private static IReadOnlyList<FilterBlock> Blocks(FilterState state) => state.Filter.GroupList[0].BlockList;

    private static List<string> Names(FilterState state) => [.. Blocks(state).Select(x => x.Name)];

    // Everything beside the first block is the very same instance.
    private static FilterBlock Edited(FilterState result)
    {
        Assert.Same(Other, result.Filter.GroupList[1]);
        Assert.Same(Second, Blocks(result)[1]);
        Assert.Same(Third, Blocks(result)[2]);
        Assert.Same(State.Filter.CustomColorCollection, result.Filter.CustomColorCollection);

        return Blocks(result)[0];
    }

    [Fact]
    public void AddBlock_AddsANewBlockAtTheEnd()
    {
        FilterState result = BlockReducers.ReduceAddBlock(State, new(Group.ID));

        Assert.Equal(["b1", "b2", "b3", "New block"], Names(result));
        Assert.Same(First, Blocks(result)[0]);
        Assert.Same(Other, result.Filter.GroupList[1]);
    }

    [Fact]
    public void RenameBlock_AndSetBlockVisibility()
    {
        FilterBlock renamed = Edited(BlockReducers.ReduceRenameBlock(State, new(Group.ID, First.ID, "x")));
        Assert.Equal("x", renamed.Name);
        Assert.Same(First.RuleList, renamed.RuleList);
        Assert.Same(First.BaseTypeList, renamed.BaseTypeList);

        Assert.False(Edited(BlockReducers.ReduceSetBlockVisibility(State, new(Group.ID, First.ID, false))).IsShow);
    }

    [Fact]
    public void SetBlockColor_AlertSound_AndDropSound()
    {
        FilterBlock colored = Edited(BlockReducers.ReduceSetBlockColor(State, new(Group.ID, First.ID, FilterKeywordEnum.SetBorderColor, Red)));
        Assert.Same(Red, Assert.IsType<FilterRule<FilterColor?>>(colored.RuleOf(FilterKeywordEnum.SetBorderColor)).Value);

        FilterBlock uncolored = Edited(BlockReducers.ReduceSetBlockColor(State, new(Group.ID, First.ID, FilterKeywordEnum.SetTextColor, null)));
        Assert.Null(uncolored.RuleOf(FilterKeywordEnum.SetTextColor));

        FilterBlock sound = Edited(BlockReducers.ReduceSetBlockAlertSound(State, new(Group.ID, First.ID, FilterKeywordEnum.CustomAlertSound)));
        Assert.Equal(FilterKeywordEnum.CustomAlertSound, sound.AlertSound?.Keyword);

        FilterBlock drop = Edited(BlockReducers.ReduceSetBlockDropSound(State, new(Group.ID, First.ID, FilterDropSoundEnum.Enabled)));
        Assert.Equal(FilterDropSoundEnum.Enabled, drop.DropSound);
    }

    [Fact]
    public void SetBlockBaseTypes_TakesTheListInItsOrder()
    {
        Assert.Equal([Orb, Warden, Relic], Edited(BlockReducers.ReduceSetBlockBaseTypes(State, new(Group.ID, First.ID, [Orb, Warden, Relic]))).BaseTypeList);
    }

    [Fact]
    public void MoveBlock_RemoveBlock_CloneBlock()
    {
        Assert.Equal(["b2", "b3", "b1"], Names(BlockReducers.ReduceMoveBlock(State, new(Group.ID, First.ID, 2))));
        Assert.Equal(["b2", "b3"], Names(BlockReducers.ReduceRemoveBlock(State, new(Group.ID, First.ID))));

        FilterState cloned = BlockReducers.ReduceCloneBlock(State, new(Group.ID, First.ID));
        Assert.Equal(["b1", "b1", "b2", "b3"], Names(cloned));
        Assert.Same(First, Blocks(cloned)[0]);
        Assert.NotEqual(First.ID, Blocks(cloned)[1].ID);
        Assert.NotEqual(First.RuleList[0].ID, Blocks(cloned)[1].RuleList[0].ID);
    }

    [Fact]
    public void NothingToChange_GivesTheSameState()
    {
        Guid g = Group.ID;
        Guid b = First.ID;
        Guid unknown = Guid.NewGuid();

        Assert.Same(State, BlockReducers.ReduceAddBlock(State, new(unknown)));
        Assert.Same(State, BlockReducers.ReduceRenameBlock(State, new(g, b, "b1")));
        Assert.Same(State, BlockReducers.ReduceRenameBlock(State, new(g, unknown, "x")));
        Assert.Same(State, BlockReducers.ReduceRenameBlock(State, new(unknown, b, "x")));
        Assert.Same(State, BlockReducers.ReduceSetBlockVisibility(State, new(g, b, true)));
        Assert.Same(State, BlockReducers.ReduceSetBlockColor(State, new(g, b, FilterKeywordEnum.SetTextColor, Red)));
        Assert.Same(State, BlockReducers.ReduceSetBlockColor(State, new(g, b, FilterKeywordEnum.SetBorderColor, null)));
        Assert.Same(State, BlockReducers.ReduceSetBlockAlertSound(State, new(g, b, FilterKeywordEnum.PlayAlertSound)));
        Assert.Same(State, BlockReducers.ReduceSetBlockDropSound(State, new(g, b, FilterDropSoundEnum.Disabled)));
        Assert.Same(State, BlockReducers.ReduceSetBlockBaseTypes(State, new(g, b, [Warden, Orb])));
        Assert.Same(State, BlockReducers.ReduceMoveBlock(State, new(g, b, 0)));
        Assert.Same(State, BlockReducers.ReduceMoveBlock(State, new(g, b, 9)));
        Assert.Same(State, BlockReducers.ReduceRemoveBlock(State, new(g, unknown)));
        Assert.Same(State, BlockReducers.ReduceCloneBlock(State, new(g, unknown)));
    }
}
