using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class RuleReducersTest
{
    // Conditions with a styling rule between them, as a block holds them: the condition list on screen leaves the styling out.
    private static readonly FilterRule A = FilterRule.FromKeyword(FilterKeywordEnum.ItemLevel);
    private static readonly FilterRule S = FilterRule.FromKeyword(FilterKeywordEnum.SetFontSize);
    private static readonly FilterRule C = FilterRule.FromKeyword(FilterKeywordEnum.Corrupted);
    private static readonly FilterBlock Block = new() { Name = "b", RuleList = [A, S, C] };
    private static readonly FilterBlock OtherBlock = FilterBlock.Default;
    private static readonly LibraryState State = new LibraryState().WithLibrary(new Library().WithBlock(Block).WithBlock(OtherBlock));

    private static IReadOnlyList<FilterRule> Rules(LibraryState state) => state.Library.BlockList.Single(x => x.ID == Block.ID).RuleList;

    private static List<Guid> Ids(LibraryState state) => [.. Rules(state).Select(x => x.ID)];

    // The rules that were not edited are the very same ones, and so are the other block and the colors.
    private static void AssertOthersUntouched(LibraryState result, params FilterRule[] ruleList)
    {
        Assert.All(ruleList, x => Assert.Contains(Rules(result), y => ReferenceEquals(x, y)));
        Assert.Same(OtherBlock, result.Library.BlockList.Single(x => x.ID == OtherBlock.ID));
        Assert.Same(State.Library.ColorCollection, result.Library.ColorCollection);
    }

    [Fact]
    public void AddCondition_AddsTheDefaultConditionAtTheEnd()
    {
        LibraryState result = RuleReducers.ReduceAddCondition(State, new(Block.ID));

        Assert.Equal(FilterRule.DefaultCondition.Keyword, Rules(result)[3].Keyword);
        AssertOthersUntouched(result, A, S, C);
    }

    [Fact]
    public void EnableRule_AddsTheRuleOfTheKeyword()
    {
        LibraryState result = RuleReducers.ReduceEnableRule(State, new(Block.ID, FilterKeywordEnum.MinimapIcon));

        Assert.IsType<FilterRule<FilterMinimapIcon?>>(Rules(result)[3]);
        AssertOthersUntouched(result, A, S, C);
    }

    [Fact]
    public void ChangeRuleKeyword_KeepsTheIDAndThePlace()
    {
        LibraryState result = RuleReducers.ReduceChangeRuleKeyword(State, new(Block.ID, A.ID, FilterKeywordEnum.Mirrored));

        Assert.Equal([A.ID, S.ID, C.ID], Ids(result));
        Assert.Equal(FilterKeywordEnum.Mirrored, Rules(result)[0].Keyword);
        Assert.IsType<FilterRule<bool>>(Rules(result)[0]);
        AssertOthersUntouched(result, S, C);
    }

    [Fact]
    public void ChangeRuleValue_PutsTheRuleInPlaceOfTheOneWithItsID()
    {
        FilterRule changed = ((FilterRule<bool>)C) with { Value = false };

        LibraryState result = RuleReducers.ReduceChangeRuleValue(State, new(Block.ID, changed));

        Assert.Same(changed, Rules(result)[2]);
        AssertOthersUntouched(result, A, S);
    }

    [Fact]
    public void RemoveRule_AndCloneRule()
    {
        LibraryState removed = RuleReducers.ReduceRemoveRule(State, new(Block.ID, S.ID));
        Assert.Equal([A.ID, C.ID], Ids(removed));
        AssertOthersUntouched(removed, A, C);

        LibraryState cloned = RuleReducers.ReduceCloneRule(State, new(Block.ID, A.ID));
        Assert.Equal(4, Rules(cloned).Count);
        Assert.NotEqual(A.ID, Rules(cloned)[1].ID);
        Assert.Equal(A.Keyword, Rules(cloned)[1].Keyword);
        AssertOthersUntouched(cloned, A, S, C);
    }

    // Dragged onto another rule, a rule lands where that one is, however many styling rules sit between them.
    [Fact]
    public void MoveRule_TakesThePlaceOfTheTarget()
    {
        Assert.Equal([S.ID, C.ID, A.ID], Ids(RuleReducers.ReduceMoveRule(State, new(Block.ID, A.ID, C.ID))));
        Assert.Equal([C.ID, A.ID, S.ID], Ids(RuleReducers.ReduceMoveRule(State, new(Block.ID, C.ID, A.ID))));
    }

    [Fact]
    public void NothingToChange_GivesTheSameState()
    {
        Guid b = Block.ID;
        Guid unknown = Guid.NewGuid();

        Assert.Same(State, RuleReducers.ReduceAddCondition(State, new(unknown)));
        Assert.Same(State, RuleReducers.ReduceEnableRule(State, new(b, FilterKeywordEnum.SetFontSize)));
        Assert.Same(State, RuleReducers.ReduceChangeRuleKeyword(State, new(b, A.ID, FilterKeywordEnum.ItemLevel)));
        Assert.Same(State, RuleReducers.ReduceChangeRuleKeyword(State, new(b, unknown, FilterKeywordEnum.Mirrored)));
        Assert.Same(State, RuleReducers.ReduceChangeRuleValue(State, new(b, ((FilterRule<bool>)C) with { Value = true })));
        Assert.Same(State, RuleReducers.ReduceChangeRuleValue(State, new(b, FilterRule.DefaultCondition)));
        Assert.Same(State, RuleReducers.ReduceMoveRule(State, new(b, A.ID, A.ID)));
        Assert.Same(State, RuleReducers.ReduceMoveRule(State, new(b, A.ID, unknown)));
        Assert.Same(State, RuleReducers.ReduceMoveRule(State, new(b, unknown, A.ID)));
        Assert.Same(State, RuleReducers.ReduceRemoveRule(State, new(b, unknown)));
        Assert.Same(State, RuleReducers.ReduceCloneRule(State, new(b, unknown)));
    }
}
