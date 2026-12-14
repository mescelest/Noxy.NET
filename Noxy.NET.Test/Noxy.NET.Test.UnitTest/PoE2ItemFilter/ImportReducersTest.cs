using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What an import does to the filter that is open.
public class ImportReducersTest
{
    private static FilterState StateOf(params FilterGroup[] groupList) => new() { Filter = new() { Name = "F", GroupList = groupList } };

    private static FilterState WithTextColor(FilterState state, FilterColor color) => state with { Filter = state.Filter.WithColorList(FilterColorTypeEnum.Text, [color]) };

    private static FilterRule TextRule(FilterColor color) => new FilterRule<FilterColor?> { Keyword = FilterKeywordEnum.SetTextColor, Value = color };

    private static Guid ColorIDOfFirstRule(FilterBlock block) => Assert.IsType<FilterRule<FilterColor?>>(block.RuleList[0]).Value!.ID;

    [Fact]
    public void ReplaceFilter_PutsTheOtherFilterInPlace()
    {
        Filter other = new() { Name = "Other" };

        Assert.Same(other, ImportReducers.ReduceReplaceFilter(StateOf(), new(other)).Filter);
    }

    [Fact]
    public void ReplaceFilter_WithTheOpenOne_ChangesNothing()
    {
        FilterState state = StateOf(FilterGroup.Default);

        Assert.Same(state, ImportReducers.ReduceReplaceFilter(state, new(state.Filter)));
    }

    [Fact]
    public void MergeGroup_NewColorIsAddedWithANewID_AndTheRulesPointAtIt()
    {
        FilterColor incoming = new() { Red = 1, Green = 2, Blue = 3 };
        FilterGroup group = FilterGroup.Default with { BlockList = [FilterBlock.Default with { RuleList = [TextRule(incoming)] }] };

        FilterState state = ImportReducers.ReduceMergeGroup(StateOf(), new(group, [new(FilterColorTypeEnum.Text, incoming)]));

        FilterColor added = Assert.Single(state.Filter.GetColorList(FilterColorTypeEnum.Text));
        Assert.NotEqual(incoming.ID, added.ID);
        Assert.Equal(added.ID, ColorIDOfFirstRule(state.Filter.GroupList.Single().BlockList[0]));
    }

    [Fact]
    public void MergeGroup_ColorWithTheSameValueIsNotDuplicated_TheExistingOneIsUsed()
    {
        FilterColor existing = new() { Red = 9, Green = 9, Blue = 9 };
        FilterColor incoming = existing with { ID = Guid.NewGuid() };
        FilterState start = WithTextColor(StateOf(), existing);
        FilterGroup group = FilterGroup.Default with { BlockList = [FilterBlock.Default with { RuleList = [TextRule(incoming)] }] };

        FilterState state = ImportReducers.ReduceMergeGroup(start, new(group, [new(FilterColorTypeEnum.Text, incoming)]));

        Assert.Single(state.Filter.GetColorList(FilterColorTypeEnum.Text));
        Assert.Equal(existing.ID, ColorIDOfFirstRule(state.Filter.GroupList.Single().BlockList[0]));
    }

    // A group imported into the filter it came from must not share IDs with the one it came from: the screen tells them apart by ID.
    [Fact]
    public void MergeGroup_ThatIsAlreadyInTheFilter_ComesInAsACopyWithNewIDs()
    {
        FilterGroup group = FilterGroup.Default;

        IReadOnlyList<FilterGroup> result = ImportReducers.ReduceMergeGroup(StateOf(group), new(group, [])).Filter.GroupList;

        Assert.Equal(2, result.Count);
        Assert.Same(group, result[0]);
        Assert.NotEqual(result[0].ID, result[1].ID);
        Assert.NotEqual(result[0].BlockList[0].ID, result[1].BlockList[0].ID);
    }

    // A block imported into the filter it came from must not share its ID with the one it came from.
    [Fact]
    public void MergeBlock_AddsItToTheGroupAsANewBlock_AndReusesAColorOfTheSameValue()
    {
        FilterColor mine = new() { Name = "Mine", Red = 1, Green = 2, Blue = 3 };
        FilterColor theirs = new() { Name = "Theirs", Red = 1, Green = 2, Blue = 3 };
        FilterBlock block = FilterBlock.Default with { RuleList = [TextRule(theirs)] };
        FilterGroup group = FilterGroup.Default with { BlockList = [block] };

        Filter result = ImportReducers.ReduceMergeBlock(WithTextColor(StateOf(group), mine), new(group.ID, block, [new(FilterColorTypeEnum.Text, theirs)])).Filter;

        IReadOnlyList<FilterBlock> blockList = result.GroupList[0].BlockList;
        Assert.Equal(2, blockList.Count);
        Assert.Same(block, blockList[0]);
        Assert.NotEqual(block.ID, blockList[1].ID);
        Assert.Equal(mine.ID, ColorIDOfFirstRule(blockList[1]));
        Assert.Single(result.GetColorList(FilterColorTypeEnum.Text));
    }

    // The group was deleted while the dialog was open.
    [Fact]
    public void MergeBlock_IntoAGroupThatIsGone_ChangesNothing_NotEvenTheColors()
    {
        FilterState state = StateOf(FilterGroup.Default);
        FilterColor newColor = new() { Red = 1 };

        Assert.Same(state, ImportReducers.ReduceMergeBlock(state, new(Guid.NewGuid(), FilterBlock.Default, [new(FilterColorTypeEnum.Text, newColor)])));
    }
}
