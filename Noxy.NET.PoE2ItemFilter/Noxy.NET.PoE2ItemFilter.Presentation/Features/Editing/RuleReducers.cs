using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public static class RuleReducers
{
    [ReducerMethod]
    public static FilterState ReduceAddCondition(FilterState state, AddConditionAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block with { RuleList = [.. block.RuleList, FilterRule.DefaultCondition] });
    }

    [ReducerMethod]
    public static FilterState ReduceEnableRule(FilterState state, EnableRuleAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.RuleOf(action.Keyword) is not null ? block : block with { RuleList = [.. block.RuleList, FilterRule.FromKeyword(action.Keyword)] });
    }

    [ReducerMethod]
    public static FilterState ReduceChangeRuleKeyword(FilterState state, ChangeRuleKeywordAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.WithRule(action.RuleID, rule => rule.Keyword == action.Keyword ? rule : FilterRule.FromKeyword(action.Keyword) with { ID = rule.ID }));
    }

    [ReducerMethod]
    public static FilterState ReduceChangeRuleValue(FilterState state, ChangeRuleValueAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.WithRule(action.Rule.ID, rule => rule.Equals(action.Rule) ? rule : action.Rule));
    }

    [ReducerMethod]
    public static FilterState ReduceMoveRule(FilterState state, MoveRuleAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.WithRuleMovedTo(action.RuleID, action.TargetRuleID));
    }

    [ReducerMethod]
    public static FilterState ReduceRemoveRule(FilterState state, RemoveRuleAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.RemoveRule(action.RuleID));
    }

    [ReducerMethod]
    public static FilterState ReduceCloneRule(FilterState state, CloneRuleAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block =>
        {
            List<FilterRule> list = [.. block.RuleList];
            int index = list.FindIndex(x => x.ID == action.RuleID);
            if (index == -1) return block;

            list.Insert(index + 1, list[index] with { ID = Guid.NewGuid() });

            return block with { RuleList = list };
        });
    }

    private static FilterState Block(FilterState state, Guid groupID, Guid blockID, Func<FilterBlock, FilterBlock> change) => state.WithFilter(state.Filter.WithGroup(groupID, group => group.WithBlock(blockID, change)));
}
