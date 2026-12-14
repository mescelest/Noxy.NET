using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public static class BlockReducers
{
    [ReducerMethod]
    public static FilterState ReduceAddBlock(FilterState state, AddBlockAction action)
    {
        return Group(state, action.GroupID, group => group with { BlockList = [.. group.BlockList, FilterBlock.Default] });
    }

    [ReducerMethod]
    public static FilterState ReduceRenameBlock(FilterState state, RenameBlockAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.Name == action.Name ? block : block with { Name = action.Name });
    }

    [ReducerMethod]
    public static FilterState ReduceSetBlockVisibility(FilterState state, SetBlockVisibilityAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.IsShow == action.IsShow ? block : block with { IsShow = action.IsShow });
    }

    [ReducerMethod]
    public static FilterState ReduceSetBlockColor(FilterState state, SetBlockColorAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.WithColor(action.Keyword, action.Color));
    }

    [ReducerMethod]
    public static FilterState ReduceSetBlockAlertSound(FilterState state, SetBlockAlertSoundAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.WithAlertSound(action.Keyword));
    }

    [ReducerMethod]
    public static FilterState ReduceSetBlockDropSound(FilterState state, SetBlockDropSoundAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.WithDropSound(action.Mode));
    }

    [ReducerMethod]
    public static FilterState ReduceSetBlockBaseTypes(FilterState state, SetBlockBaseTypesAction action)
    {
        return Block(state, action.GroupID, action.BlockID, block => block.BaseTypeList.SequenceEqual(action.BaseTypeList) ? block : block with { BaseTypeList = action.BaseTypeList });
    }

    [ReducerMethod]
    public static FilterState ReduceMoveBlock(FilterState state, MoveBlockAction action)
    {
        return Group(state, action.GroupID, group => group.WithBlockMovedTo(action.BlockID, action.Index));
    }

    [ReducerMethod]
    public static FilterState ReduceRemoveBlock(FilterState state, RemoveBlockAction action)
    {
        return Group(state, action.GroupID, group => group.BlockList.All(x => x.ID != action.BlockID) ? group : group with { BlockList = [.. group.BlockList.Where(x => x.ID != action.BlockID)] });
    }

    [ReducerMethod]
    public static FilterState ReduceCloneBlock(FilterState state, CloneBlockAction action)
    {
        return Group(state, action.GroupID, group =>
        {
            List<FilterBlock> list = [.. group.BlockList];
            int index = list.FindIndex(x => x.ID == action.BlockID);
            if (index == -1) return group;

            list.Insert(index + 1, list[index].CopyWithNewIDs());

            return group with { BlockList = list };
        });
    }

    private static FilterState Group(FilterState state, Guid groupID, Func<FilterGroup, FilterGroup> change) => state.WithFilter(state.Filter.WithGroup(groupID, change));

    private static FilterState Block(FilterState state, Guid groupID, Guid blockID, Func<FilterBlock, FilterBlock> change) => Group(state, groupID, group => group.WithBlock(blockID, change));
}
