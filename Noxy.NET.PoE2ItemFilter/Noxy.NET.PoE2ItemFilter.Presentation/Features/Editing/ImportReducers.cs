using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public static class ImportReducers
{
    [ReducerMethod]
    public static FilterState ReduceReplaceFilter(FilterState state, ReplaceFilterAction action)
    {
        return ReferenceEquals(state.Filter, action.Filter) ? state : state with { Filter = action.Filter };
    }

    [ReducerMethod]
    public static FilterState ReduceMergeGroup(FilterState state, MergeGroupAction action)
    {
        Filter filter = MergeColors(state.Filter, action.ColorList, out Dictionary<FilterColor, FilterColor> map);

        FilterGroup group = action.Group with { BlockList = [.. action.Group.BlockList.Select(block => block with { RuleList = [.. block.RuleList.Select(rule => MapColor(map, rule))] })] };

        // A group that is already here comes in as a copy of it.
        if (filter.GroupList.Any(x => x.ID == group.ID))
        {
            group = group.CopyWithNewIDs();
        }

        return state with { Filter = filter with { GroupList = [.. filter.GroupList, group] } };
    }

    [ReducerMethod]
    public static FilterState ReduceMergeBlock(FilterState state, MergeBlockAction action)
    {
        // The group may have been deleted while the dialog was open: then nothing comes in, its colors neither.
        if (state.Filter.GroupList.All(x => x.ID != action.GroupID)) return state;

        Filter filter = MergeColors(state.Filter, action.ColorList, out Dictionary<FilterColor, FilterColor> map);

        // New IDs: the block may come from this very filter.
        FilterBlock block = action.Block with { ID = Guid.NewGuid(), RuleList = [.. action.Block.RuleList.Select(rule => MapColor(map, rule) with { ID = Guid.NewGuid() })] };

        return state with { Filter = filter with { GroupList = [.. filter.GroupList.Select(x => x.ID == action.GroupID ? x with { BlockList = [.. x.BlockList, block] } : x)] } };
    }

    // The filter with the incoming colors added. One of the same value as a color that is there is not added: the map says which color stands for each incoming one.
    private static Filter MergeColors(Filter filter, IReadOnlyList<FilterColorExport> incomingList, out Dictionary<FilterColor, FilterColor> map)
    {
        map = [];

        foreach (FilterColorExport incoming in incomingList)
        {
            IReadOnlyList<FilterColor> list = filter.GetColorList(incoming.Type);
            FilterColor? match = list.FirstOrDefault(color => color.ValueEquals(incoming.Color));
            if (match is null)
            {
                match = incoming.Color with { ID = Guid.NewGuid() };
                filter = filter.WithColorList(incoming.Type, [.. list, match]);
            }

            map[incoming.Color] = match;
        }

        return filter;
    }

    private static FilterRule MapColor(Dictionary<FilterColor, FilterColor> map, FilterRule rule)
    {
        if (rule is FilterRule<FilterColor?> { Value: { } color } ruleColor && map.TryGetValue(color, out FilterColor? matched))
        {
            return ruleColor with { Value = matched };
        }

        return rule;
    }
}
