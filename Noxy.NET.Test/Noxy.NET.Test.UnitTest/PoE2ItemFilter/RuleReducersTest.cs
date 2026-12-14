using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class RuleReducersTest
{
    // Conditions with a styling rule between them, as a block holds them: the condition list on screen leaves the styling out.
    private static readonly FilterRule A = FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel);
    private static readonly FilterRule S = FilterRule.FromKeyword(FilterKeywordEnum.SetFontSize);
    private static readonly FilterRule C = FilterRule.FromKeyword(FilterKeywordEnum.Corrupted);
    private static readonly FilterBlock Block = new() { Name = "b", RuleList = [A, S, C] };
    private static readonly FilterBlock OtherBlock = FilterBlock.Default;
    private static readonly FilterGroup Group = new() { Name = "G", BlockList = [Block, OtherBlock] };
    private static readonly FilterState State = new() { Filter = new() { Name = "F", GroupList = [Group] } };

    private static IReadOnlyList<FilterRule> Rules(FilterState state) => state.Filter.GroupList[0].BlockList[0].RuleList;

    private static List<Guid> Ids(FilterState state) => [.. Rules(state).Select(x => x.ID)];

    // The rules that were not edited are the very same ones, and so are the other block and the colors.
    private static void AssertOthersUntouched(FilterState result, params FilterRule[] ruleList)
    {
        Assert.All(ruleList, x => Assert.Contains(Rules(result), y => ReferenceEquals(x, y)));
        Assert.Same(OtherBlock, result.Filter.GroupList[0].BlockList[1]);
        Assert.Same(State.Filter.CustomColorCollection, result.Filter.CustomColorCollection);
    }

    [Fact]
    public void AddCondition_AddsTheDefaultConditionAtTheEnd()
    {
        FilterState result = RuleReducers.ReduceAddCondition(State, new(Group.ID, Block.ID));

        Assert.Equal(FilterRule.DefaultCondition.Keyword, Rules(result)[3].Keyword);
        AssertOthersUntouched(result, A, S, C);
    }

    [Fact]
    public void EnableRule_AddsTheRuleOfTheKeyword()
    {
        FilterState result = RuleReducers.ReduceEnableRule(State, new(Group.ID, Block.ID, FilterKeywordEnum.MinimapIcon));

        Assert.IsType<FilterRule<FilterMinimapIcon?>>(Rules(result)[3]);
        AssertOthersUntouched(result, A, S, C);
    }

    [Fact]
    public void ChangeRuleKeyword_KeepsTheIDAndThePlace()
    {
        FilterState result = RuleReducers.ReduceChangeRuleKeyword(State, new(Group.ID, Block.ID, A.ID, FilterKeywordEnum.Mirrored));

        Assert.Equal([A.ID, S.ID, C.ID], Ids(result));
        Assert.Equal(FilterKeywordEnum.Mirrored, Rules(result)[0].Keyword);
        Assert.IsType<FilterRule<bool>>(Rules(result)[0]);
        AssertOthersUntouched(result, S, C);
    }

    [Fact]
    public void ChangeRuleValue_PutsTheRuleInPlaceOfTheOneWithItsID()
    {
        FilterRule changed = ((FilterRule<bool>)C) with { Value = false };

        FilterState result = RuleReducers.ReduceChangeRuleValue(State, new(Group.ID, Block.ID, changed));

        Assert.Same(changed, Rules(result)[2]);
        AssertOthersUntouched(result, A, S);
    }

    [Fact]
    public void RemoveRule_AndCloneRule()
    {
        FilterState removed = RuleReducers.ReduceRemoveRule(State, new(Group.ID, Block.ID, S.ID));
        Assert.Equal([A.ID, C.ID], Ids(removed));
        AssertOthersUntouched(removed, A, C);

        FilterState cloned = RuleReducers.ReduceCloneRule(State, new(Group.ID, Block.ID, A.ID));
        Assert.Equal(4, Rules(cloned).Count);
        Assert.NotEqual(A.ID, Rules(cloned)[1].ID);
        Assert.Equal(A.Keyword, Rules(cloned)[1].Keyword);
        AssertOthersUntouched(cloned, A, S, C);
    }

    // Dragged onto another rule, a rule lands where that one is, however many styling rules sit between them.
    [Fact]
    public void MoveRule_TakesThePlaceOfTheTarget()
    {
        Assert.Equal([S.ID, C.ID, A.ID], Ids(RuleReducers.ReduceMoveRule(State, new(Group.ID, Block.ID, A.ID, C.ID))));
        Assert.Equal([C.ID, A.ID, S.ID], Ids(RuleReducers.ReduceMoveRule(State, new(Group.ID, Block.ID, C.ID, A.ID))));
    }

    [Fact]
    public void NothingToChange_GivesTheSameState()
    {
        Guid g = Group.ID;
        Guid b = Block.ID;
        Guid unknown = Guid.NewGuid();

        Assert.Same(State, RuleReducers.ReduceAddCondition(State, new(g, unknown)));
        Assert.Same(State, RuleReducers.ReduceEnableRule(State, new(g, b, FilterKeywordEnum.SetFontSize)));
        Assert.Same(State, RuleReducers.ReduceChangeRuleKeyword(State, new(g, b, A.ID, FilterKeywordEnum.ItemLevel)));
        Assert.Same(State, RuleReducers.ReduceChangeRuleKeyword(State, new(g, b, unknown, FilterKeywordEnum.Mirrored)));
        Assert.Same(State, RuleReducers.ReduceChangeRuleValue(State, new(g, b, ((FilterRule<bool>)C) with { Value = true })));
        Assert.Same(State, RuleReducers.ReduceChangeRuleValue(State, new(g, b, FilterRule.DefaultCondition)));
        Assert.Same(State, RuleReducers.ReduceMoveRule(State, new(g, b, A.ID, A.ID)));
        Assert.Same(State, RuleReducers.ReduceMoveRule(State, new(g, b, A.ID, unknown)));
        Assert.Same(State, RuleReducers.ReduceMoveRule(State, new(g, b, unknown, A.ID)));
        Assert.Same(State, RuleReducers.ReduceRemoveRule(State, new(g, b, unknown)));
        Assert.Same(State, RuleReducers.ReduceCloneRule(State, new(g, b, unknown)));
    }
}
