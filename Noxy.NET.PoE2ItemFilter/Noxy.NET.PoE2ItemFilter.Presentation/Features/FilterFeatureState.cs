using System.Collections.Immutable;
using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

[FeatureState]
public record FilterFeatureState
{
    public Filter Filter { get; init; } = new()
    {
        Name = "MyFilter",
        GroupList = [FilterGroup.Default],
        CustomColorCollection = new()
        {
            [FilterColorTypeEnum.Border] = [FilterColor.DefaultBorder],
            [FilterColorTypeEnum.Text] = [FilterColor.DefaultText],
            [FilterColorTypeEnum.Background] = [FilterColor.DefaultBackground],
        }
    };

    public bool IsLoading { get; init; }

    public static Func<FilterFeatureState, FilterGroup> SelectGroup(Guid groupId)
    {
        return state => state.Filter.GroupList.FirstOrDefault(group => group.ID == groupId) ?? FilterGroup.Default;
    }

    // SelectGroup answers with a default group for an id that is not in the filter; this tells the two apart.
    public static Func<FilterFeatureState, bool> SelectGroupExists(Guid groupId)
    {
        return state => state.Filter.GroupList.Any(group => group.ID == groupId);
    }

    public static Func<FilterFeatureState, string> SelectGroupName(Guid groupId)
    {
        return state => SelectGroup(groupId)(state).Name;
    }

    public static Func<FilterFeatureState, ImmutableArray<FilterGroup>> SelectGroupList()
    {
        return state => [.. state.Filter.GroupList];
    }

    public static Func<FilterFeatureState, ImmutableArray<Guid>> SelectGroupIDList()
    {
        return state => [.. SelectGroupList()(state).Select(group => group.ID)];
    }

    public static Func<FilterFeatureState, FilterBlock> SelectBlock(Guid groupId, Guid blockId)
    {
        return state => SelectGroup(groupId)(state).BlockList.FirstOrDefault(block => block.ID == blockId) ?? FilterBlock.Default;
    }

    public static Func<FilterFeatureState, ImmutableArray<Guid>> SelectBlockIDList(Guid groupId)
    {
        return state => [.. SelectGroup(groupId)(state).BlockList.Select(block => block.ID)];
    }

    public static Func<FilterFeatureState, int> SelectBlockBaseTypeCount(Guid groupId, Guid blockId)
    {
        return state => SelectBlock(groupId, blockId)(state).BaseTypeList.Count;
    }

    public static Func<FilterFeatureState, int> SelectBlockRuleCount(Guid groupId, Guid blockId)
    {
        return state => SelectBlock(groupId, blockId)(state).RuleList.Count;
    }

    public static Func<FilterFeatureState, ImmutableArray<FilterRule>> SelectRuleList(Guid groupId, Guid blockId)
    {
        return state => [.. SelectBlock(groupId, blockId)(state).RuleList];
    }

    public static Func<FilterFeatureState, ImmutableArray<Guid>> SelectRuleIDList(Guid groupId, Guid blockId)
    {
        return state => { return [.. SelectRuleList(groupId, blockId)(state).Select(rule => rule.ID)]; };
    }

    public static Func<FilterFeatureState, FilterRule> SelectRule(Guid groupId, Guid blockId, Guid ruleId)
    {
        return state => { return SelectBlock(groupId, blockId)(state).RuleList.FirstOrDefault(rule => rule.ID == ruleId) ?? FilterRule.Default; };
    }

    public static Func<FilterFeatureState, ImmutableDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>> SelectCustomColorList()
    {
        return state => state.Filter.CustomColorCollection.ToImmutableDictionary();
    }

    public static Func<FilterFeatureState, ImmutableArray<FilterColor>> SelectColorListByTab(FilterColorTypeEnum tab)
    {
        return state => state.Filter.CustomColorCollection.TryGetValue(tab, out IReadOnlyList<FilterColor>? list) ? [.. list] : [];
    }
}
