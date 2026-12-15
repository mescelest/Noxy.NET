using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public static class RuleReducers
{
    [ReducerMethod]
    public static LibraryState ReduceAddCondition(LibraryState state, AddConditionAction action)
    {
        return Block(state, action.BlockID, block => block with { RuleList = [.. block.RuleList, FilterRule.DefaultCondition] });
    }

    [ReducerMethod]
    public static LibraryState ReduceEnableRule(LibraryState state, EnableRuleAction action)
    {
        return Block(state, action.BlockID, block => block.RuleOf(action.Keyword) is not null ? block : block with { RuleList = [.. block.RuleList, FilterRule.FromKeyword(action.Keyword)] });
    }

    [ReducerMethod]
    public static LibraryState ReduceChangeRuleKeyword(LibraryState state, ChangeRuleKeywordAction action)
    {
        return Block(state, action.BlockID, block => block.WithRule(action.RuleID, rule => rule.Keyword == action.Keyword ? rule : FilterRule.FromKeyword(action.Keyword) with { ID = rule.ID }));
    }

    [ReducerMethod]
    public static LibraryState ReduceChangeRuleValue(LibraryState state, ChangeRuleValueAction action)
    {
        return Block(state, action.BlockID, block => block.WithRule(action.Rule.ID, rule => rule.Equals(action.Rule) ? rule : action.Rule));
    }

    [ReducerMethod]
    public static LibraryState ReduceMoveRule(LibraryState state, MoveRuleAction action)
    {
        return Block(state, action.BlockID, block => block.WithRuleMovedTo(action.RuleID, action.TargetRuleID));
    }

    [ReducerMethod]
    public static LibraryState ReduceRemoveRule(LibraryState state, RemoveRuleAction action)
    {
        return Block(state, action.BlockID, block => block.RemoveRule(action.RuleID));
    }

    [ReducerMethod]
    public static LibraryState ReduceCloneRule(LibraryState state, CloneRuleAction action)
    {
        return Block(state, action.BlockID, block =>
        {
            List<FilterRule> list = [.. block.RuleList];
            int index = list.FindIndex(x => x.ID == action.RuleID);
            if (index == -1) return block;

            list.Insert(index + 1, list[index] with { ID = Guid.NewGuid() });

            return block with { RuleList = list };
        });
    }

    private static LibraryState Block(LibraryState state, Guid blockID, Func<FilterBlock, FilterBlock> change) => state.WithLibrary(state.Library.WithBlock(blockID, change));
}
