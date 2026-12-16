using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using static Noxy.NET.Test.PoE2ItemFilter.SubscribedSample;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What came from a subscription cannot be changed, whichever way the change comes.
public class LibraryReadOnlyTest
{
    private static readonly LibraryState State = new() { Library = Sample, OpenFilterID = TakenFilter.ID };

    private static readonly Dictionary<string, Func<LibraryState, LibraryState>> EditCollection = new()
    {
        ["rename color"] = x => LibraryReducers.ReduceRenameColor(x, new(Red.ID, "Blue")),
        ["color value"] = x => LibraryReducers.ReduceSetColorValue(x, new(Red.ID, 1, 2, 3, 4)),
        ["rename block"] = x => LibraryReducers.ReduceRenameBlock(x, new(Taken.ID, "New")),
        ["block color"] = x => LibraryReducers.ReduceSetBlockColor(x, new(Taken.ID, FilterKeywordEnum.SetBorderColor, Red)),
        ["rule"] = x => RuleReducers.ReduceRemoveRule(x, new(Taken.ID, Taken.RuleList[0].ID)),
        ["rename group"] = x => LibraryReducers.ReduceRenameGroup(x, new(TakenGroup.ID, "New")),
        ["move block"] = x => LibraryReducers.ReduceMoveBlockInGroup(x, new(TakenGroup.ID, Second.ID, 0)),
        ["remove block"] = x => LibraryReducers.ReduceRemoveBlockFromGroup(x, new(TakenGroup.ID, Second.ID)),
        ["add block"] = x => LibraryReducers.ReduceAddBlockToGroup(x, new(TakenGroup.ID, Own.ID, null)),
        ["rename filter"] = x => LibraryReducers.ReduceRenameFilter(x, new(TakenFilter.ID, "New")),
        ["switch group"] = x => LibraryReducers.ReduceSetGroupEnabled(x, new(TakenGroup.ID, false)),
        ["move group"] = x => LibraryReducers.ReduceMoveGroupInFilter(x, new(OtherTakenGroup.ID, 0)),
        ["replace group"] = x => LibraryReducers.ReduceReplaceGroupInFilter(x, new(TakenGroup.ID, OwnGroup.ID))
    };

    public static TheoryData<string> EditList => [.. EditCollection.Keys];

    [Theory]
    [MemberData(nameof(EditList))]
    public void EditReducers_LeaveReadOnlyItemsAlone(string edit)
    {
        Assert.Same(State, EditCollection[edit](State));
    }

    [Fact]
    public void Delete_OfAReadOnlyItem_DoesNothing()
    {
        Assert.Same(Sample, Sample.WithoutColor(Red.ID));
        Assert.Same(Sample, Sample.WithoutBlock(Taken.ID));
        Assert.Same(Sample, Sample.WithoutGroup(TakenGroup.ID));
        Assert.Same(Sample, Sample.WithoutFilter(TakenFilter.ID));
    }

    [Fact]
    public void OwnFilter_CanUseASubscribedGroup()
    {
        LibraryState result = LibraryReducers.ReduceAddGroupToFilter(State, new(TakenGroup.ID, null, OwnFilter.ID));

        Assert.True(result.Library.FilterList.Single(x => x.ID == OwnFilter.ID).Uses(TakenGroup.ID));
    }

    [Fact]
    public void Duplicate_OfASubscribedBlock_IsEditable()
    {
        LibraryState result = LibraryReducers.ReduceDuplicateBlock(State, new(null, Taken.ID));

        FilterBlock copy = result.Library.BlockList.Single(x => State.Library.BlockList.All(y => y.ID != x.ID));
        Assert.False(result.Library.IsReadOnly(LibraryItemKindEnum.Block, copy.ID));
    }

    [Fact]
    public void ImportBlockExport_IntoASubscribedGroup_AddsNothingToTheGroup()
    {
        LibraryExport export = new() { BlockList = [new() { Name = "Imported" }] };

        Assert.Same(State, LibraryReducers.ReduceImportBlockExport(State, new(TakenGroup.ID, export)));
    }
}
