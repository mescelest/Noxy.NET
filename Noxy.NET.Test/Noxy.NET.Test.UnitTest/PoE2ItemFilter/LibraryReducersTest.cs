using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Every action of the library: what it changes, and that what it does not touch is the very same instance.
public class LibraryReducersTest
{
    private static readonly FilterColor Red = new() { Name = "Red", Red = 255, Green = 0, Blue = 0 };
    private static readonly FilterColor Blue = new() { Name = "Blue", Red = 0, Green = 0, Blue = 255 };

    private static readonly FilterBlock First = FilterBlock.Default.WithColor(FilterKeywordEnum.SetTextColor, Red) with { Name = "b1", BaseTypeList = [Warden, Orb] };
    private static readonly FilterBlock Second = new() { Name = "b2" };
    private static readonly FilterBlock Third = new() { Name = "b3" };

    private static readonly LibraryGroup A = new() { Name = "A", BlockIDList = [First.ID, Second.ID, Third.ID] };
    private static readonly LibraryGroup B = new() { Name = "B", BlockIDList = [First.ID] };
    private static readonly LibraryGroup C = new() { Name = "C" };

    private static readonly Filter Open = new() { Name = "Open", GroupRefList = [new() { GroupID = A.ID }, new() { GroupID = B.ID }] };
    private static readonly Filter Other = new() { Name = "Other", GroupRefList = [new() { GroupID = A.ID }] };

    private static readonly Library Sample = new Library()
        .WithColor(FilterColorTypeEnum.Text, Red).WithColor(FilterColorTypeEnum.Text, Blue)
        .WithBlock(First).WithBlock(Second).WithBlock(Third)
        .WithGroup(A).WithGroup(B).WithGroup(C)
        .WithFilter(Open).WithFilter(Other);

    private static readonly LibraryState State = new LibraryState { Library = Sample }.WithLibrary(Sample) with { OpenFilterID = Open.ID, IsLoading = false };

    private static List<string> Names(IEnumerable<LibraryGroup> list) => [.. list.Select(x => x.Name)];

    private static List<Guid> BlocksOf(LibraryState state, LibraryGroup group) => [.. state.Library.GroupList.Single(x => x.ID == group.ID).BlockIDList];

    #region -- The library --

    [Fact]
    public void Loaded_ALibraryWithFilters_ReplacesTheStarterAndOpensTheFirst()
    {
        LibraryState result = LibraryReducers.ReduceLoaded(new(), new(Sample));

        Assert.Same(Sample, result.Library);
        Assert.Equal(Open.ID, result.OpenFilterID);
        Assert.False(result.IsLoading);
    }

    [Fact]
    public void Loaded_ALibraryWithBlocksButNoFilters_IsTaken()
    {
        Library blocks = new Library().WithBlock(FilterBlock.Default);

        LibraryState result = LibraryReducers.ReduceLoaded(new(), new(blocks));

        Assert.Same(blocks, result.Library);
        Assert.Null(result.OpenFilterID);
    }

    [Fact]
    public void Loaded_TheOpenFilterStaysOpen()
    {
        Filter first = new() { Name = "First" };
        Filter second = new() { Name = "Second" };
        Library library = new Library().WithFilter(first).WithFilter(second);

        LibraryState result = LibraryReducers.ReduceLoaded(new() { Library = library, OpenFilterID = second.ID }, new(library.WithFilter(first with { Name = "Renamed" })));

        Assert.Equal(second.ID, result.OpenFilterID);
    }

    [Fact]
    public void Loaded_AnEmptyLibrary_KeepsTheStarterOne()
    {
        LibraryState starter = new();

        LibraryState result = LibraryReducers.ReduceLoaded(starter, new(new Library()));

        Assert.Same(starter.Library, result.Library);
        Assert.Equal(starter.OpenFilterID, result.OpenFilterID);
        Assert.False(result.IsLoading);
    }

    [Fact]
    public void ReplaceLibrary_KeepsTheOpenFilterThatIsStillThere_ElseOpensTheFirst()
    {
        Assert.Equal(Other.ID, LibraryReducers.ReduceReplaceLibrary(State with { OpenFilterID = Other.ID }, new(Sample.WithBlock(Third with { Name = "x" }))).OpenFilterID);
        Assert.Equal(Open.ID, LibraryReducers.ReduceReplaceLibrary(State with { OpenFilterID = Guid.NewGuid() }, new(Sample.WithBlock(Third with { Name = "x" }))).OpenFilterID);
        Assert.Same(State, LibraryReducers.ReduceReplaceLibrary(State, new(State.Library)));
    }

    #endregion -- The library --

    #region -- Colors --

    [Fact]
    public void AddColor_AddsAWhiteColorWithoutANameToTheType()
    {
        LibraryState result = LibraryReducers.ReduceAddColor(State, new(FilterColorTypeEnum.Border));

        FilterColor added = Assert.Single(result.Library.GetColorList(FilterColorTypeEnum.Border));
        Assert.Equal((255, 255, 255, 255, string.Empty), (added.Red, added.Green, added.Blue, added.Alpha, added.Name));
        Assert.Same(State.Library.GetColorList(FilterColorTypeEnum.Text), result.Library.GetColorList(FilterColorTypeEnum.Text));
    }

    [Fact]
    public void RenameColor_AndSetColorValue_ChangeThatColorInPlace()
    {
        LibraryState renamed = LibraryReducers.ReduceRenameColor(State, new(Red.ID, "Crimson"));
        LibraryState valued = LibraryReducers.ReduceSetColorValue(State, new(Red.ID, 1, 2, 3, 4));

        Assert.Equal(["Crimson", "Blue"], renamed.Library.GetColorList(FilterColorTypeEnum.Text).Select(x => x.Name));
        FilterColor changed = valued.Library.GetColorList(FilterColorTypeEnum.Text)[0];
        Assert.Equal((1, 2, 3, 4, Red.ID), (changed.Red, changed.Green, changed.Blue, changed.Alpha, changed.ID));
        Assert.Same(Blue, valued.Library.GetColorList(FilterColorTypeEnum.Text)[1]);
    }

    [Fact]
    public void DuplicateColor_PutsACopyUnderANewIDAfterTheOriginal()
    {
        LibraryState result = LibraryReducers.ReduceDuplicateColor(State, new(Red.ID));

        IReadOnlyList<FilterColor> list = result.Library.GetColorList(FilterColorTypeEnum.Text);
        Assert.Equal(["Red", "Red", "Blue"], list.Select(x => x.Name));
        Assert.NotEqual(Red.ID, list[1].ID);
        Assert.True(Red.ValueEquals(list[1]));
    }

    [Fact]
    public void DeleteColor_ClearsTheRulesThatUsedIt_AndRestoreBringsThemBack()
    {
        LibraryState deleted = LibraryReducers.ReduceDeleteColor(State, new(Red.ID));

        Assert.Null(deleted.Library.BlockList.Single(x => x.ID == First.ID).ColorIDOf(FilterKeywordEnum.SetTextColor));
        Assert.DoesNotContain(deleted.Library.AllColors, x => x.ID == Red.ID);

        LibraryState restored = LibraryReducers.ReduceRestoreFromTrash(deleted, new(deleted.Library.TrashList.Single().ID));

        Assert.Equal(Red.ID, restored.Library.BlockList.Single(x => x.ID == First.ID).ColorIDOf(FilterKeywordEnum.SetTextColor));
        Assert.Empty(restored.Library.TrashList);
    }

    #endregion -- Colors --

    #region -- Blocks --

    [Fact]
    public void AddBlock_WithAGroup_AddsANewBlockAtTheEndOfIt()
    {
        LibraryState result = LibraryReducers.ReduceAddBlock(State, new(A.ID));

        List<Guid> ids = BlocksOf(result, A);
        Assert.Equal([First.ID, Second.ID, Third.ID], ids.Take(3));
        Assert.Equal("New block", result.Library.BlockList.Single(x => x.ID == ids[3]).Name);
        Assert.Equal(4, result.Library.BlockList.Count);
    }

    [Fact]
    public void AddBlock_WithoutAGroup_OnlyJoinsTheLibrary()
    {
        LibraryState result = LibraryReducers.ReduceAddBlock(State, new(null));

        Assert.Equal(4, result.Library.BlockList.Count);
        Assert.Same(State.Library.GroupList, result.Library.GroupList);
    }

    [Fact]
    public void RenameBlock_AndSetBlockVisibility()
    {
        FilterBlock renamed = LibraryReducers.ReduceRenameBlock(State, new(First.ID, "x")).Library.BlockList.Single(x => x.ID == First.ID);
        Assert.Equal("x", renamed.Name);
        Assert.Same(First.RuleList, renamed.RuleList);

        FilterBlock hidden = LibraryReducers.ReduceSetBlockVisibility(State, new(First.ID, false)).Library.BlockList.Single(x => x.ID == First.ID);
        Assert.False(hidden.IsShow);
    }

    [Fact]
    public void ABlockEdit_ReachesEveryGroupThatHoldsTheBlock()
    {
        LibraryState result = LibraryReducers.ReduceRenameBlock(State, new(First.ID, "shared"));

        Assert.Equal("shared", result.Library.ResolveGroup(A.ID)!.BlockList[0].Name);
        Assert.Equal("shared", result.Library.ResolveGroup(B.ID)!.BlockList[0].Name);
        Assert.Same(Second, result.Library.ResolveGroup(A.ID)!.BlockList[1]);
    }

    [Fact]
    public void SetBlockColor_AlertSound_AndDropSound()
    {
        LibraryState colored = LibraryReducers.ReduceSetBlockColor(State, new(Second.ID, FilterKeywordEnum.SetBorderColor, Blue));
        Assert.Equal(Blue.ID, colored.Library.BlockList.Single(x => x.ID == Second.ID).ColorIDOf(FilterKeywordEnum.SetBorderColor));

        LibraryState cleared = LibraryReducers.ReduceSetBlockColor(State, new(First.ID, FilterKeywordEnum.SetTextColor, null));
        Assert.Null(cleared.Library.BlockList.Single(x => x.ID == First.ID).RuleOf(FilterKeywordEnum.SetTextColor));

        FilterBlock sound = LibraryReducers.ReduceSetBlockAlertSound(State, new(Second.ID, FilterKeywordEnum.PlayAlertSound)).Library.BlockList.Single(x => x.ID == Second.ID);
        Assert.Equal(FilterKeywordEnum.PlayAlertSound, sound.AlertSound!.Keyword);

        FilterBlock dropped = LibraryReducers.ReduceSetBlockDropSound(State, new(Second.ID, FilterDropSoundEnum.Disabled)).Library.BlockList.Single(x => x.ID == Second.ID);
        Assert.Equal(FilterDropSoundEnum.Disabled, dropped.DropSound);
    }

    [Fact]
    public void SetBlockBaseTypes_TakesTheListInItsOrder()
    {
        FilterBlock result = LibraryReducers.ReduceSetBlockBaseTypes(State, new(First.ID, [Orb, Warden])).Library.BlockList.Single(x => x.ID == First.ID);

        Assert.Equal([Orb, Warden], result.BaseTypeList);
    }

    [Fact]
    public void DuplicateBlock_PutsACopyUnderNewIDsAfterTheOriginalInThatGroup()
    {
        LibraryState result = LibraryReducers.ReduceDuplicateBlock(State, new(A.ID, First.ID));

        List<Guid> ids = BlocksOf(result, A);
        Assert.Equal(4, ids.Count);
        Assert.Equal(First.ID, ids[0]);
        FilterBlock copy = result.Library.BlockList.Single(x => x.ID == ids[1]);
        Assert.NotEqual(First.ID, copy.ID);
        Assert.NotEqual(First.RuleList[0].ID, copy.RuleList[0].ID);
        Assert.Equal(First.Name, copy.Name);
        Assert.Equal([First.ID], BlocksOf(result, B));
    }

    [Fact]
    public void DuplicateBlock_WithNoGroup_PutsTheCopyInTheLibraryOnly()
    {
        LibraryState result = LibraryReducers.ReduceDuplicateBlock(State, new(null, First.ID));

        Assert.Equal(4, result.Library.BlockList.Count);
        FilterBlock copy = result.Library.BlockList[^1];
        Assert.NotEqual(First.ID, copy.ID);
        Assert.Equal(First.Name, copy.Name);
        Assert.Empty(result.Library.UsedBy(LibraryItemKindEnum.Block, copy.ID));
        Assert.Same(A, result.Library.GroupList.Single(x => x.ID == A.ID));
    }

    [Fact]
    public void DuplicateBlock_OfABlockThatIsNotInTheLibrary_ChangesNothing()
    {
        Assert.Same(State, LibraryReducers.ReduceDuplicateBlock(State, new(null, Guid.NewGuid())));
    }

    [Fact]
    public void AddBlockCopyToGroup_PutsACopyInNoLinkInTheGroupAtThePlace_AndKeepsTheOriginalWhereItWas()
    {
        FilterBlock subscribed = First with { Name = "Taken" };
        LibraryState state = State.WithLibrary(State.Library.WithBlock(subscribed));

        LibraryState result = LibraryReducers.ReduceAddBlockCopyToGroup(state, new(C.ID, First.ID, 0));

        List<Guid> ids = BlocksOf(result, C);
        FilterBlock copy = result.Library.BlockList.Single(x => x.ID == ids[0]);
        Assert.Single(ids);
        Assert.NotEqual(First.ID, copy.ID);
        Assert.DoesNotContain(result.Library.LinkList, x => x.ItemList.Any(y => y.ID == copy.ID));
        Assert.Equal(subscribed.Name, copy.Name);
        Assert.NotEqual(subscribed.RuleList.Select(x => x.ID), copy.RuleList.Select(x => x.ID));
        Assert.Same(subscribed, result.Library.BlockList.Single(x => x.ID == First.ID));
        Assert.Equal(4, result.Library.BlockList.Count);
    }

    [Fact]
    public void AddBlockCopyToGroup_ToAGroupOrFromABlockThatIsNotThere_ChangesNothing()
    {
        Assert.Same(State, LibraryReducers.ReduceAddBlockCopyToGroup(State, new(Guid.NewGuid(), First.ID, null)));
        Assert.Same(State, LibraryReducers.ReduceAddBlockCopyToGroup(State, new(C.ID, Guid.NewGuid(), null)));
    }

    [Fact]
    public void MoveBlockInGroup_RemoveBlockFromGroup_AddBlockToGroup()
    {
        Assert.Equal([Second.ID, Third.ID, First.ID], BlocksOf(LibraryReducers.ReduceMoveBlockInGroup(State, new(A.ID, First.ID, 2)), A));
        Assert.Equal([First.ID, Third.ID], BlocksOf(LibraryReducers.ReduceRemoveBlockFromGroup(State, new(A.ID, Second.ID)), A));
        Assert.Equal([First.ID, Second.ID], BlocksOf(LibraryReducers.ReduceAddBlockToGroup(State, new(B.ID, Second.ID, null)), B));
        Assert.Equal([Second.ID, First.ID], BlocksOf(LibraryReducers.ReduceAddBlockToGroup(State, new(B.ID, Second.ID, 0)), B));
        Assert.Equal(3, LibraryReducers.ReduceRemoveBlockFromGroup(State, new(A.ID, Second.ID)).Library.BlockList.Count);
    }

    [Fact]
    public void DeleteBlock_LeavesEveryGroup_AndRestoreBringsItBack()
    {
        LibraryState deleted = LibraryReducers.ReduceDeleteBlock(State, new(First.ID));

        Assert.DoesNotContain(First.ID, BlocksOf(deleted, A));
        Assert.DoesNotContain(First.ID, BlocksOf(deleted, B));

        LibraryState restored = LibraryReducers.ReduceRestoreFromTrash(deleted, new(deleted.Library.TrashList.Single().ID));

        Assert.Equal([First.ID, Second.ID, Third.ID], BlocksOf(restored, A));
        Assert.Equal([First.ID], BlocksOf(restored, B));
    }

    #endregion -- Blocks --

    #region -- Groups --

    [Fact]
    public void AddGroup_AddsANewGroupToTheLibraryAndTheOpenFilter()
    {
        LibraryState result = LibraryReducers.ReduceAddGroup(State, new());

        Assert.Equal(4, result.Library.GroupList.Count);
        Assert.Equal("New group", result.Library.ResolveFilter(Open.ID)!.GroupList[^1].Name);
        Assert.Single(result.Library.ResolveFilter(Open.ID)!.GroupList[^1].BlockList);
        Assert.Single(result.Library.ResolveFilter(Other.ID)!.GroupList);
    }

    [Fact]
    public void AddGroup_FromTheLibrary_AddsTheGroupToTheLibraryOnly()
    {
        LibraryState result = LibraryReducers.ReduceAddGroup(State, new(false));

        Assert.Equal(4, result.Library.GroupList.Count);
        Assert.Same(State.OpenFilter, result.OpenFilter);
        Assert.Same(Other, result.Library.FilterList.Single(x => x.ID == Other.ID));
    }

    [Fact]
    public void RenameGroup_RenamesThatGroup()
    {
        LibraryState result = LibraryReducers.ReduceRenameGroup(State, new(A.ID, "A2"));

        Assert.Equal(["A2", "B", "C"], Names(result.Library.GroupList));
        Assert.Same(A.BlockIDList, result.Library.GroupList[0].BlockIDList);
    }

    [Fact]
    public void DuplicateGroup_IsAGroupOfItsOwnThatHoldsTheSameBlocks_AfterTheOriginalInTheOpenFilter()
    {
        LibraryState result = LibraryReducers.ReduceDuplicateGroup(State, new(A.ID));

        ResolvedFilter filter = result.Library.ResolveFilter(Open.ID)!;
        Assert.Equal(["A", "A", "B"], filter.GroupList.Select(x => x.Name));
        Assert.NotEqual(A.ID, filter.GroupList[1].ID);
        Assert.Equal(A.BlockIDList, filter.GroupList[1].Group.BlockIDList);
        Assert.Equal(["A"], result.Library.ResolveFilter(Other.ID)!.GroupList.Select(x => x.Name));
        Assert.Equal(3, result.Library.BlockList.Count);
    }

    [Fact]
    public void DeleteGroup_AndDeleteGroups_LeaveEveryFilter_AndRestoreBringsThemBack()
    {
        LibraryState one = LibraryReducers.ReduceDeleteGroup(State, new(A.ID));
        Assert.Equal(["B"], one.Library.ResolveFilter(Open.ID)!.GroupList.Select(x => x.Name));
        Assert.Empty(one.Library.ResolveFilter(Other.ID)!.GroupList);

        LibraryState several = LibraryReducers.ReduceDeleteGroups(State, new([A.ID, C.ID]));
        Assert.Equal(["B"], Names(several.Library.GroupList));
        Assert.Equal(2, several.Library.TrashList.Count);

        LibraryState restored = LibraryReducers.ReduceRestoreFromTrash(one, new(one.Library.TrashList.Single().ID));
        Assert.Equal(["A", "B"], restored.Library.ResolveFilter(Open.ID)!.GroupList.Select(x => x.Name));
        Assert.Equal(["A"], restored.Library.ResolveFilter(Other.ID)!.GroupList.Select(x => x.Name));
    }

    #endregion -- Groups --

    #region -- Filters --

    [Fact]
    public void AddFilter_OpensTheNewFilter()
    {
        LibraryState result = LibraryReducers.ReduceAddFilter(State, new());

        Assert.Equal(3, result.Library.FilterList.Count);
        Assert.Equal(result.Library.FilterList[2].ID, result.OpenFilterID);
    }

    [Fact]
    public void RenameFilter_OpenFilter_AndDeleteFilter()
    {
        Assert.Equal("Z", LibraryReducers.ReduceRenameFilter(State, new(Open.ID, "Z")).OpenFilter!.Name);
        Assert.Equal(Other.ID, LibraryReducers.ReduceOpenFilter(State, new(Other.ID)).OpenFilterID);
        Assert.Same(State, LibraryReducers.ReduceOpenFilter(State, new(Guid.NewGuid())));

        LibraryState deleted = LibraryReducers.ReduceDeleteFilter(State, new(Open.ID));
        Assert.Equal(Other.ID, deleted.OpenFilterID);

        LibraryState none = LibraryReducers.ReduceDeleteFilter(deleted, new(Other.ID));
        Assert.Null(none.OpenFilterID);
        Assert.Null(none.OpenFilter);

        LibraryState back = LibraryReducers.ReduceRestoreFromTrash(none, new(none.Library.TrashList[^1].ID));
        Assert.Equal(Other.ID, back.OpenFilterID);
    }

    [Fact]
    public void GroupsOfAFilter_AddRemoveMoveEnableReplace()
    {
        Assert.Equal([A.ID, C.ID], LibraryReducers.ReduceAddGroupToFilter(State, new(C.ID, null, Other.ID)).Library.FilterList.Single(x => x.ID == Other.ID).GroupRefList.Select(x => x.GroupID));
        Assert.Equal([A.ID, C.ID, B.ID], LibraryReducers.ReduceAddGroupToFilter(State, new(C.ID, 1)).OpenFilter!.GroupRefList.Select(x => x.GroupID));
        Assert.Equal([B.ID], LibraryReducers.ReduceRemoveGroupFromFilter(State, new(A.ID)).OpenFilter!.GroupRefList.Select(x => x.GroupID));
        Assert.Equal([B.ID, A.ID], LibraryReducers.ReduceMoveGroupInFilter(State, new(A.ID, 1)).OpenFilter!.GroupRefList.Select(x => x.GroupID));
        Assert.False(LibraryReducers.ReduceSetGroupEnabled(State, new(A.ID, false)).OpenFilter!.GroupRefList[0].IsEnabled);
        Assert.Equal([C.ID, B.ID], LibraryReducers.ReduceReplaceGroupInFilter(State, new(A.ID, C.ID)).OpenFilter!.GroupRefList.Select(x => x.GroupID));
        Assert.Equal(3, LibraryReducers.ReduceRemoveGroupFromFilter(State, new(A.ID)).Library.GroupList.Count);
    }

    [Fact]
    public void AddGroupToFilter_ReplaceGroup_WithAGroupThatIsNotInTheLibrary_ChangesNothing()
    {
        Assert.Same(State, LibraryReducers.ReduceAddGroupToFilter(State, new(Guid.NewGuid(), null)));
        Assert.Same(State, LibraryReducers.ReduceReplaceGroupInFilter(State, new(A.ID, Guid.NewGuid())));
    }

    [Fact]
    public void AddGroupCopyToFilter_CopiesTheGroupAndEachOfItsBlocks_ThenAddsTheCopyToTheFilterAtThePlace()
    {
        LibraryGroup subscribed = A with { Name = "Taken" };
        LibraryState state = State.WithLibrary(State.Library.WithGroup(subscribed));

        LibraryState result = LibraryReducers.ReduceAddGroupCopyToFilter(state, new(A.ID, 1, Other.ID));

        Filter filter = result.Library.FilterList.Single(x => x.ID == Other.ID);
        Assert.Equal([A.ID, filter.GroupRefList[1].GroupID], filter.GroupRefList.Select(x => x.GroupID));
        LibraryGroup copy = result.Library.GroupList.Single(x => x.ID == filter.GroupRefList[1].GroupID);
        Assert.NotEqual(A.ID, copy.ID);
        Assert.DoesNotContain(result.Library.LinkList, x => x.ItemList.Any(y => y.ID == copy.ID));
        Assert.Equal(subscribed.Name, copy.Name);
        Assert.Equal(3, copy.BlockIDList.Count);
        Assert.Empty(copy.BlockIDList.Intersect(A.BlockIDList));
        Assert.Equal([First.Name, Second.Name, Third.Name], result.Library.BlocksOf(copy).Select(x => x.Name));
        Assert.Equal(6, result.Library.BlockList.Count);
        Assert.Same(state.Library.GroupList.Single(x => x.ID == A.ID), result.Library.GroupList.Single(x => x.ID == A.ID));
    }

    [Fact]
    public void AddGroupCopyToFilter_ToTheOpenFilterWithNoFilterID_AndOfAGroupThatIsNotThere()
    {
        LibraryState result = LibraryReducers.ReduceAddGroupCopyToFilter(State, new(C.ID, null));

        Assert.Equal(3, result.OpenFilter!.GroupRefList.Count);
        Assert.Same(State, LibraryReducers.ReduceAddGroupCopyToFilter(State, new(Guid.NewGuid(), null)));
    }

    [Fact]
    public void DuplicateFilter_PutsACopyUnderANewIDThatUsesTheSameGroups_AndOpensNothingNew()
    {
        LibraryState result = LibraryReducers.ReduceDuplicateFilter(State, new(Open.ID));

        Assert.Equal(3, result.Library.FilterList.Count);
        Filter copy = result.Library.FilterList[^1];
        Assert.NotEqual(Open.ID, copy.ID);
        Assert.Equal(Open.Name, copy.Name);
        Assert.Equal([A.ID, B.ID], copy.GroupRefList.Select(x => x.GroupID));
        Assert.Equal(Open.ID, result.OpenFilterID);
        Assert.Equal(3, result.Library.UsedBy(LibraryItemKindEnum.Group, A.ID).Count);
    }

    [Fact]
    public void DuplicateFilter_OfAFilterThatIsNotInTheLibrary_ChangesNothing()
    {
        Assert.Same(State, LibraryReducers.ReduceDuplicateFilter(State, new(Guid.NewGuid())));
    }

    #endregion -- Filters --

    #region -- Trash --

    [Fact]
    public void EmptyTrash_DropsWhatWasDeleted()
    {
        LibraryState deleted = LibraryReducers.ReduceDeleteBlock(State, new(Third.ID));

        Assert.Empty(LibraryReducers.ReduceEmptyTrash(deleted, new()).Library.TrashList);
    }

    [Fact]
    public void RestoreFromTrash_AlsoBringsBackWhatTheItemNeedsFromTheTrash()
    {
        FilterBlock painted = Third.WithColorRef(FilterKeywordEnum.SetTextColor, Blue.ID);
        LibraryState state = State.WithLibrary(State.Library.WithBlock(painted));
        LibraryState deleted = LibraryReducers.ReduceDeleteColor(LibraryReducers.ReduceDeleteBlock(state, new(Third.ID)), new(Blue.ID));
        Guid blockEntryID = deleted.Library.TrashList.Single(x => x.Kind == LibraryItemKindEnum.Block).ID;

        LibraryState restored = LibraryReducers.ReduceRestoreFromTrash(deleted, new(blockEntryID));

        Assert.Empty(restored.Library.TrashList);
        Assert.True(restored.Library.TryGetColor(Blue.ID, out _));
        Assert.Equal(Blue.ID, restored.Library.BlockList.Single(x => x.ID == Third.ID).ColorIDOf(FilterKeywordEnum.SetTextColor));
    }

    [Fact]
    public void DeleteFromTrash_DropsThatEntryForGood_AndAnUnknownEntryChangesNothing()
    {
        LibraryState deleted = LibraryReducers.ReduceDeleteBlock(LibraryReducers.ReduceDeleteBlock(State, new(First.ID)), new(Second.ID));
        Guid entryID = deleted.Library.TrashList[0].ID;

        LibraryState result = LibraryReducers.ReduceDeleteFromTrash(deleted, new(entryID));

        Assert.Equal([Second.ID], result.Library.TrashList.Select(x => x.ItemID));
        Assert.Same(deleted, LibraryReducers.ReduceDeleteFromTrash(deleted, new(Guid.NewGuid())));
    }

    #endregion -- Trash --

    #region -- Files --

    private static LibraryExport ExportOf(LibraryItemKindEnum kind, Guid id) => Sample.ClosureOf(kind, id).Export;

    [Fact]
    public void ImportFilterExport_JoinsTheLibrary_AndOpensTheFilter()
    {
        LibraryExport export = ExportOf(LibraryItemKindEnum.Filter, Other.ID);

        LibraryState result = LibraryReducers.ReduceImportFilterExport(new LibraryState { Library = new Library() }.WithLibrary(new Library()) with { OpenFilterID = null }, new(export));

        Assert.Equal(Other.ID, result.OpenFilterID);
        Assert.Equal(["A"], result.Library.ResolveFilter(Other.ID)!.GroupList.Select(x => x.Name));
        Assert.True(result.Library.TryGetColor(Red.ID, out _));
    }

    [Fact]
    public void ImportGroupExport_AddsTheGroupsToTheOpenFilter_AndNothingTwice()
    {
        LibraryState empty = new LibraryState().WithLibrary(new Library().WithFilter(new Filter { Name = "F" })) is var s ? s with { OpenFilterID = s.Library.FilterList[0].ID } : throw new InvalidOperationException();
        LibraryExport export = ExportOf(LibraryItemKindEnum.Group, B.ID);

        LibraryState once = LibraryReducers.ReduceImportGroupExport(empty, new(export));
        LibraryState twice = LibraryReducers.ReduceImportGroupExport(once, new(export));

        Assert.Equal(["B"], once.OpenFilter!.GroupRefList.Select(x => once.Library.GroupList.Single(g => g.ID == x.GroupID).Name));
        Assert.Same(once.Library, twice.Library);
    }

    [Fact]
    public void ImportBlockExport_AddsTheBlockToTheGroup_AndNotToAGroupThatIsGone()
    {
        LibraryState start = State.WithLibrary(State.Library.WithoutBlock(Third.ID));
        LibraryExport export = ExportOf(LibraryItemKindEnum.Block, Third.ID);

        LibraryState result = LibraryReducers.ReduceImportBlockExport(start, new(C.ID, export));
        Assert.Equal([Third.ID], BlocksOf(result, C));

        Assert.Same(start, LibraryReducers.ReduceImportBlockExport(start, new(Guid.NewGuid(), export)));
    }

    #endregion -- Files --

    [Fact]
    public void NothingToChange_GivesTheSameState()
    {
        Assert.Same(State, LibraryReducers.ReduceRenameColor(State, new(Red.ID, "Red")));
        Assert.Same(State, LibraryReducers.ReduceRenameColor(State, new(Guid.NewGuid(), "x")));
        Assert.Same(State, LibraryReducers.ReduceSetColorValue(State, new(Red.ID, 255, 0, 0, 255)));
        Assert.Same(State, LibraryReducers.ReduceRenameBlock(State, new(First.ID, "b1")));
        Assert.Same(State, LibraryReducers.ReduceSetBlockVisibility(State, new(First.ID, true)));
        Assert.Same(State, LibraryReducers.ReduceSetBlockBaseTypes(State, new(First.ID, [Warden, Orb])));
        Assert.Same(State, LibraryReducers.ReduceRenameGroup(State, new(A.ID, "A")));
        Assert.Same(State, LibraryReducers.ReduceMoveGroupInFilter(State, new(A.ID, 0)));
        Assert.Same(State, LibraryReducers.ReduceMoveBlockInGroup(State, new(A.ID, First.ID, 0)));
        Assert.Same(State, LibraryReducers.ReduceRemoveBlockFromGroup(State, new(C.ID, First.ID)));
        Assert.Same(State, LibraryReducers.ReduceDeleteBlock(State, new(Guid.NewGuid())));
        Assert.Same(State, LibraryReducers.ReduceDeleteColor(State, new(Guid.NewGuid())));
        Assert.Same(State, LibraryReducers.ReduceRestoreFromTrash(State, new(Guid.NewGuid())));
        Assert.Same(State, LibraryReducers.ReduceEmptyTrash(State, new()));
        Assert.Same(State, LibraryReducers.ReduceSetGroupEnabled(State, new(A.ID, true)));
    }

    [Fact]
    public void Loaded_AnEmptyLibraryAfterASavedOne_IsTaken()
    {
        LibraryState loaded = LibraryReducers.ReduceLoaded(new(), new(Sample));

        LibraryState result = LibraryReducers.ReduceLoaded(loaded, new(new Library()));

        Assert.Empty(result.Library.FilterList);
        Assert.Null(result.OpenFilterID);
    }
}
