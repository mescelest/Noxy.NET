using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public static class GroupReducers
{
    [ReducerMethod]
    public static FilterState ReduceAddGroup(FilterState state, AddGroupAction action)
    {
        return state.WithFilter(state.Filter with { GroupList = [.. state.Filter.GroupList, FilterGroup.Default] });
    }

    [ReducerMethod]
    public static FilterState ReduceRenameGroup(FilterState state, RenameGroupAction action)
    {
        return state.WithFilter(state.Filter.WithGroup(action.GroupID, group => group.Name == action.Name ? group : group with { Name = action.Name }));
    }

    [ReducerMethod]
    public static FilterState ReduceMoveGroup(FilterState state, MoveGroupAction action)
    {
        return state.WithFilter(state.Filter.WithGroupMovedTo(action.GroupID, action.Index));
    }

    [ReducerMethod]
    public static FilterState ReduceRemoveGroup(FilterState state, RemoveGroupAction action) => Remove(state, [action.GroupID]);

    [ReducerMethod]
    public static FilterState ReduceRemoveGroups(FilterState state, RemoveGroupsAction action) => Remove(state, action.GroupIDList);

    [ReducerMethod]
    public static FilterState ReduceCloneGroup(FilterState state, CloneGroupAction action)
    {
        List<FilterGroup> list = [.. state.Filter.GroupList];
        int index = list.FindIndex(x => x.ID == action.GroupID);
        if (index == -1) return state;

        list.Insert(index + 1, list[index].CopyWithNewIDs());

        return state.WithFilter(state.Filter with { GroupList = list });
    }

    private static FilterState Remove(FilterState state, IReadOnlyList<Guid> groupIDList)
    {
        if (!state.Filter.GroupList.Any(x => groupIDList.Contains(x.ID))) return state;

        return state.WithFilter(state.Filter with { GroupList = [.. state.Filter.GroupList.Where(x => !groupIDList.Contains(x.ID))] });
    }
}
