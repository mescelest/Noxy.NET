using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

// Every edit is a change of the library; one that changes nothing gives the same state.
public static class LibraryReducers
{
    #region -- The library --

    // While the library is read nothing is written: an older one would be sent over what is being read.
    [ReducerMethod(typeof(LibraryLoadAction))]
    public static LibraryState ReduceLoad(LibraryState state) => state with { IsLoading = true, LoadProblem = null };

    [ReducerMethod]
    public static LibraryState ReduceLoadFailed(LibraryState state, LibraryLoadFailedAction action) => state with { LoadProblem = action.Problem };

    [ReducerMethod]
    public static LibraryState ReduceLoaded(LibraryState state, LibraryLoadedAction action)
    {
        // Nothing saved yet: the starter library stays, and so does any edit made while it was being read.
        // A blank library over an untouched starter is one that was never saved. Over anything else, it is what is left.
        if (IsBlank(action.Library) && ReferenceEquals(state.Library, state.Starter)) return state with { IsLoading = false };

        Guid? open = state.OpenFilterID is { } id && action.Library.TryGetFilter(id, out _) ? id : action.Library.FilterList.FirstOrDefault()?.ID;

        return state with { Library = action.Library, OpenFilterID = open, IsLoading = false };
    }

    [ReducerMethod]
    public static LibraryState ReduceReplaceLibrary(LibraryState state, ReplaceLibraryAction action)
    {
        if (ReferenceEquals(state.Library, action.Library)) return state;

        Guid? open = state.OpenFilterID is { } id && action.Library.TryGetFilter(id, out _) ? id : action.Library.FilterList.FirstOrDefault()?.ID;

        return state with { Library = action.Library, OpenFilterID = open };
    }

    #endregion -- The library --

    #region -- Colors --

    [ReducerMethod]
    public static LibraryState ReduceAddColor(LibraryState state, AddColorAction action) => state.WithLibrary(state.Library.WithColor(action.Type, new FilterColor()));

    [ReducerMethod]
    public static LibraryState ReduceRenameColor(LibraryState state, RenameColorAction action)
    {
        return state.WithLibrary(state.Library.WithColor(action.ColorID, color => color.Name == action.Name ? color : color with { Name = action.Name }));
    }

    [ReducerMethod]
    public static LibraryState ReduceSetColorValue(LibraryState state, SetColorValueAction action)
    {
        return state.WithLibrary(state.Library.WithColor(action.ColorID, color =>
            color.Red == action.Red && color.Green == action.Green && color.Blue == action.Blue && color.Alpha == action.Alpha ? color : color with { Red = action.Red, Green = action.Green, Blue = action.Blue, Alpha = action.Alpha }));
    }

    [ReducerMethod]
    public static LibraryState ReduceDuplicateColor(LibraryState state, DuplicateColorAction action)
    {
        foreach ((FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) in state.Library.ColorCollection)
        {
            if (list.FirstOrDefault(x => x.ID == action.ColorID) is not { } color) continue;

            List<FilterColor> copied = [.. list];
            copied.Insert(copied.IndexOf(color) + 1, color with { ID = Guid.NewGuid() });

            return state.WithLibrary(state.Library.WithColorList(type, copied));
        }

        return state;
    }

    [ReducerMethod]
    public static LibraryState ReduceDeleteColor(LibraryState state, DeleteColorAction action) => state.WithLibrary(state.Library.WithoutColor(action.ColorID));

    #endregion -- Colors --

    #region -- Blocks --

    [ReducerMethod]
    public static LibraryState ReduceAddBlock(LibraryState state, AddBlockAction action)
    {
        FilterBlock block = FilterBlock.Default;
        Library library = state.Library.WithBlock(block);

        if (action.GroupID is { } groupID) library = library.WithGroup(groupID, group => group.WithBlockAdded(block.ID));

        return state.WithLibrary(library);
    }

    [ReducerMethod]
    public static LibraryState ReduceRenameBlock(LibraryState state, RenameBlockAction action)
    {
        return Block(state, action.BlockID, block => block.Name == action.Name ? block : block with { Name = action.Name });
    }

    [ReducerMethod]
    public static LibraryState ReduceSetBlockVisibility(LibraryState state, SetBlockVisibilityAction action)
    {
        return Block(state, action.BlockID, block => block.IsShow == action.IsShow ? block : block with { IsShow = action.IsShow });
    }

    [ReducerMethod]
    public static LibraryState ReduceSetBlockColor(LibraryState state, SetBlockColorAction action) => Block(state, action.BlockID, block => block.WithColor(action.Keyword, action.Color));

    [ReducerMethod]
    public static LibraryState ReduceSetBlockAlertSound(LibraryState state, SetBlockAlertSoundAction action) => Block(state, action.BlockID, block => block.WithAlertSound(action.Keyword));

    [ReducerMethod]
    public static LibraryState ReduceSetBlockDropSound(LibraryState state, SetBlockDropSoundAction action) => Block(state, action.BlockID, block => block.WithDropSound(action.Mode));

    [ReducerMethod]
    public static LibraryState ReduceSetBlockBaseTypes(LibraryState state, SetBlockBaseTypesAction action)
    {
        return Block(state, action.BlockID, block => block.BaseTypeList.SequenceEqual(action.BaseTypeList) ? block : block with { BaseTypeList = action.BaseTypeList });
    }

    [ReducerMethod]
    public static LibraryState ReduceDuplicateBlock(LibraryState state, DuplicateBlockAction action)
    {
        if (!state.Library.TryGetBlock(action.BlockID, out FilterBlock? block)) return state;

        FilterBlock copy = block.CopyWithNewIDs();
        if (action.GroupID is not { } groupID) return state.WithLibrary(state.Library.WithBlock(copy));
        if (!state.Library.TryGetGroup(groupID, out LibraryGroup? group)) return state;

        int index = group.BlockIDList.ToList().IndexOf(block.ID);

        return state.WithLibrary(state.Library.WithBlock(copy).WithGroup(groupID, g => g.WithBlockAdded(copy.ID, index == -1 ? null : index + 1)));
    }

    [ReducerMethod]
    public static LibraryState ReduceDeleteBlock(LibraryState state, DeleteBlockAction action) => state.WithLibrary(state.Library.WithoutBlock(action.BlockID));

    [ReducerMethod]
    public static LibraryState ReduceAddBlockToGroup(LibraryState state, AddBlockToGroupAction action)
    {
        return state.Library.TryGetBlock(action.BlockID, out _) ? state.WithLibrary(state.Library.WithGroup(action.GroupID, group => group.WithBlockAdded(action.BlockID, action.Index))) : state;
    }

    [ReducerMethod]
    public static LibraryState ReduceAddBlockCopyToGroup(LibraryState state, AddBlockCopyToGroupAction action)
    {
        if (!state.Library.TryGetBlock(action.BlockID, out FilterBlock? block) || !state.Library.TryGetGroup(action.GroupID, out _)) return state;

        FilterBlock copy = block.CopyWithNewIDs();

        return state.WithLibrary(state.Library.WithBlock(copy).WithGroup(action.GroupID, group => group.WithBlockAdded(copy.ID, action.Index)));
    }

    [ReducerMethod]
    public static LibraryState ReduceRemoveBlockFromGroup(LibraryState state, RemoveBlockFromGroupAction action)
    {
        return state.WithLibrary(state.Library.WithGroup(action.GroupID, group => group.WithBlockRemoved(action.BlockID)));
    }

    [ReducerMethod]
    public static LibraryState ReduceMoveBlockInGroup(LibraryState state, MoveBlockInGroupAction action)
    {
        return state.WithLibrary(state.Library.WithGroup(action.GroupID, group => group.WithBlockMovedTo(action.BlockID, action.Index)));
    }

    private static LibraryState Block(LibraryState state, Guid blockID, Func<FilterBlock, FilterBlock> change) => state.WithLibrary(state.Library.WithBlock(blockID, change));

    #endregion -- Blocks --

    #region -- Groups --

    [ReducerMethod]
    public static LibraryState ReduceAddGroup(LibraryState state, AddGroupAction action)
    {
        FilterBlock block = FilterBlock.Default;
        LibraryGroup group = new() { Name = PresentationTexts.NewGroup, BlockIDList = [block.ID] };
        Library library = state.Library.WithBlock(block).WithGroup(group);

        if (action.ToOpenFilter && state.OpenFilterID is { } filterID) library = library.WithFilter(filterID, filter => filter.WithGroupAdded(group.ID));

        return state.WithLibrary(library);
    }

    [ReducerMethod]
    public static LibraryState ReduceRenameGroup(LibraryState state, RenameGroupAction action)
    {
        return state.WithLibrary(state.Library.WithGroup(action.GroupID, group => group.Name == action.Name ? group : group with { Name = action.Name }));
    }

    [ReducerMethod]
    public static LibraryState ReduceDuplicateGroup(LibraryState state, DuplicateGroupAction action)
    {
        if (!state.Library.TryGetGroup(action.GroupID, out LibraryGroup? group)) return state;

        LibraryGroup copy = group with { ID = Guid.NewGuid() };
        Library library = state.Library.WithGroup(copy);

        // A subscribed filter cannot take the copy in; the library still does.
        if (state.OpenFilter is { } filter && filter.Uses(group.ID) && !state.Library.IsReadOnly(LibraryItemKindEnum.Filter, filter.ID))
        {
            int index = filter.GroupRefList.ToList().FindIndex(x => x.GroupID == group.ID);
            library = library.WithFilter(filter.ID, f => f.WithGroupAdded(copy.ID, index + 1));
        }

        return state.WithLibrary(library);
    }

    [ReducerMethod]
    public static LibraryState ReduceDeleteGroup(LibraryState state, DeleteGroupAction action) => state.WithLibrary(state.Library.WithoutGroup(action.GroupID));

    [ReducerMethod]
    public static LibraryState ReduceDeleteGroups(LibraryState state, DeleteGroupsAction action)
    {
        Library library = state.Library;
        foreach (Guid groupID in action.GroupIDList) library = library.WithoutGroup(groupID);

        return state.WithLibrary(library);
    }

    #endregion -- Groups --

    #region -- Filters --

    [ReducerMethod]
    public static LibraryState ReduceAddFilter(LibraryState state, AddFilterAction action)
    {
        Filter filter = new() { Name = PresentationTexts.NewFilter };

        return state.WithLibrary(state.Library.WithFilter(filter)) with { OpenFilterID = filter.ID };
    }

    [ReducerMethod]
    public static LibraryState ReduceRenameFilter(LibraryState state, RenameFilterAction action)
    {
        return state.WithLibrary(state.Library.WithFilter(action.FilterID, filter => filter.Name == action.Name ? filter : filter with { Name = action.Name }));
    }

    [ReducerMethod]
    public static LibraryState ReduceDuplicateFilter(LibraryState state, DuplicateFilterAction action)
    {
        if (!state.Library.TryGetFilter(action.FilterID, out Filter? filter)) return state;

        return state.WithLibrary(state.Library.WithFilter(filter with { ID = Guid.CreateVersion7() }));
    }

    [ReducerMethod]
    public static LibraryState ReduceDeleteFilter(LibraryState state, DeleteFilterAction action)
    {
        Library library = state.Library.WithoutFilter(action.FilterID);
        if (ReferenceEquals(library, state.Library)) return state;

        Guid? open = state.OpenFilterID == action.FilterID ? library.FilterList.FirstOrDefault()?.ID : state.OpenFilterID;

        return state with { Library = library, OpenFilterID = open };
    }

    [ReducerMethod]
    public static LibraryState ReduceOpenFilter(LibraryState state, OpenFilterAction action)
    {
        return state.OpenFilterID == action.FilterID || !state.Library.TryGetFilter(action.FilterID, out _) ? state : state with { OpenFilterID = action.FilterID };
    }

    [ReducerMethod]
    public static LibraryState ReduceAddGroupToFilter(LibraryState state, AddGroupToFilterAction action)
    {
        return state.Library.TryGetGroup(action.GroupID, out _) ? Filter(state, action.FilterID, filter => filter.WithGroupAdded(action.GroupID, action.Index)) : state;
    }

    [ReducerMethod]
    public static LibraryState ReduceAddGroupCopyToFilter(LibraryState state, AddGroupCopyToFilterAction action)
    {
        if (!state.Library.TryGetGroup(action.GroupID, out LibraryGroup? group) || (action.FilterID ?? state.OpenFilterID) is not { } filterID) return state;

        Library library = state.Library;
        List<Guid> copyIDList = [];
        foreach (FilterBlock block in library.BlocksOf(group).ToList())
        {
            FilterBlock blockCopy = block.CopyWithNewIDs();
            library = library.WithBlock(blockCopy);
            copyIDList.Add(blockCopy.ID);
        }

        LibraryGroup copy = group with { ID = Guid.CreateVersion7(), BlockIDList = copyIDList };

        return state.WithLibrary(library.WithGroup(copy).WithFilter(filterID, filter => filter.WithGroupAdded(copy.ID, action.Index)));
    }

    [ReducerMethod]
    public static LibraryState ReduceRemoveGroupFromFilter(LibraryState state, RemoveGroupFromFilterAction action) => Filter(state, action.FilterID, filter => filter.WithGroupRemoved(action.GroupID));

    [ReducerMethod]
    public static LibraryState ReduceSetGroupEnabled(LibraryState state, SetGroupEnabledAction action) => Filter(state, action.FilterID, filter => filter.WithGroupEnabled(action.GroupID, action.IsEnabled));

    [ReducerMethod]
    public static LibraryState ReduceMoveGroupInFilter(LibraryState state, MoveGroupInFilterAction action) => Filter(state, action.FilterID, filter => filter.WithGroupMovedTo(action.GroupID, action.Index));

    [ReducerMethod]
    public static LibraryState ReduceReplaceGroupInFilter(LibraryState state, ReplaceGroupInFilterAction action)
    {
        return state.Library.TryGetGroup(action.NewGroupID, out _) ? Filter(state, action.FilterID, filter => filter.WithGroupReplaced(action.GroupID, action.NewGroupID)) : state;
    }

    // The filter of the ID, or the open one for null.
    private static LibraryState Filter(LibraryState state, Guid? filterID, Func<Filter, Filter> change)
    {
        return (filterID ?? state.OpenFilterID) is { } id ? state.WithLibrary(state.Library.WithFilter(id, change)) : state;
    }

    #endregion -- Filters --

    #region -- Publications --

    // These change what is read-only and the links, so they set the library themselves.
    [ReducerMethod]
    public static LibraryState ReducePublished(LibraryState state, PublishedAction action) => state with { Library = LibraryPublishing.WithPublished(state.Library, action.Package, action.Hash) };

    [ReducerMethod]
    public static LibraryState ReduceSubscribed(LibraryState state, SubscribedAction action)
    {
        return Replaced(state, LibrarySubscription.Subscribe(state.Library, action.Package, action.Hash).Library, state.OpenFilterID);
    }

    [ReducerMethod]
    public static LibraryState ReduceCopied(LibraryState state, CopiedAction action)
    {
        return Replaced(state, LibrarySubscription.AddCopy(state.Library, action.Package).Library, state.OpenFilterID);
    }

    [ReducerMethod]
    public static LibraryState ReduceRestored(LibraryState state, RestoredAction action)
    {
        return Replaced(state, LibraryPublishing.WithRestored(state.Library, action.Package, action.Hash), state.OpenFilterID);
    }

    [ReducerMethod]
    public static LibraryState ReduceUpdateAccepted(LibraryState state, UpdateAcceptedAction action)
    {
        return Replaced(state, LibrarySubscription.Update(state.Library, action.LinkID, action.Package, action.Hash), state.OpenFilterID);
    }

    [ReducerMethod]
    public static LibraryState ReduceFork(LibraryState state, ForkAction action)
    {
        ForkResult result = LibrarySubscription.Fork(state.Library, action.LinkID);
        LibraryLink? link = state.Library.LinkList.FirstOrDefault(x => x.ID == action.LinkID);

        // The open filter is the forked one: its copy stays open.
        return Replaced(state, result.Library, state.OpenFilterID is { } open && open == link?.RootID ? result.RootID : state.OpenFilterID);
    }

    [ReducerMethod]
    public static LibraryState ReduceRemoveSubscription(LibraryState state, RemoveSubscriptionAction action)
    {
        return Replaced(state, LibrarySubscription.Remove(state.Library, action.LinkID), state.OpenFilterID);
    }

    // The new library, with the wanted filter open when it has it and another one when not.
    private static LibraryState Replaced(LibraryState state, Library library, Guid? wanted)
    {
        if (ReferenceEquals(state.Library, library)) return state;

        Guid? open = wanted is { } id && library.TryGetFilter(id, out _) ? id : library.FilterList.FirstOrDefault()?.ID;

        return state with { Library = library, OpenFilterID = open };
    }

    #endregion -- Publications --

    #region -- Trash --

    [ReducerMethod]
    public static LibraryState ReduceRestoreFromTrash(LibraryState state, RestoreFromTrashAction action)
    {
        Library library = state.Library.RestoreWithNeeds(action.EntryID);
        LibraryState restored = state.WithLibrary(library);

        // A library that lost its last filter opens the one that returns.
        return restored.OpenFilterID is null ? restored with { OpenFilterID = library.FilterList.FirstOrDefault()?.ID } : restored;
    }

    [ReducerMethod]
    public static LibraryState ReduceDeleteFromTrash(LibraryState state, DeleteFromTrashAction action) => state.WithLibrary(state.Library.WithoutTrashEntry(action.EntryID));

    [ReducerMethod]
    public static LibraryState ReduceEmptyTrash(LibraryState state, EmptyTrashAction action) => state.WithLibrary(state.Library.WithTrashEmptied());

    #endregion -- Trash --

    #region -- Files --

    [ReducerMethod]
    public static LibraryState ReduceImportFilterExport(LibraryState state, ImportFilterExportAction action)
    {
        if (action.Export.Filter is not { } filter) return state;

        return state.WithLibrary(state.Library.Merge(action.Export)) with { OpenFilterID = filter.ID };
    }

    // Each group of the file joins the open filter, unless it is in it already.
    [ReducerMethod]
    public static LibraryState ReduceImportGroupExport(LibraryState state, ImportGroupExportAction action)
    {
        Library library = state.Library.Merge(action.Export);

        if (state.OpenFilterID is { } filterID)
        {
            foreach (LibraryGroup group in action.Export.GroupList) library = library.WithFilter(filterID, filter => filter.WithGroupAdded(group.ID));
        }

        return state.WithLibrary(library);
    }

    // The group may have been deleted while the dialog was open: then nothing comes in, its colors neither.
    [ReducerMethod]
    public static LibraryState ReduceImportBlockExport(LibraryState state, ImportBlockExportAction action)
    {
        if (!state.Library.TryGetGroup(action.GroupID, out _)) return state;

        Library library = state.Library.Merge(action.Export);
        foreach (FilterBlock block in action.Export.BlockList) library = library.WithGroup(action.GroupID, group => group.WithBlockAdded(block.ID));

        return state.WithLibrary(library);
    }

    #endregion -- Files --

    // Nothing at all, which is what a library that was never saved reads as.
    private static bool IsBlank(Library library)
    {
        return library.BlockList.Count == 0 && library.GroupList.Count == 0 && library.FilterList.Count == 0 && library.LinkList.Count == 0 && library.TrashList.Count == 0 && !library.AllColors.Any();
    }
}
