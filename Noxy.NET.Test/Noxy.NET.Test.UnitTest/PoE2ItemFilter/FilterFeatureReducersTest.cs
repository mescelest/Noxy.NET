using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Pins what the reducers do today: the code moved to its own project and these make sure it did not change on the way.
public class FilterFeatureReducersTest
{
    private static FilterRule Rule(FilterKeywordEnum keyword = FilterKeywordEnum.SetFontSize) => FilterRule.FromKeyword(keyword);

    private static FilterBlock Block(string name, params FilterRule[] ruleList) => new() { Name = name, RuleList = ruleList };

    private static FilterGroup Group(string name, params FilterBlock[] blockList) => new() { Name = name, BlockList = blockList };

    private static FilterFeatureState StateOf(params FilterGroup[] groupList) => new() { Filter = new() { Name = "F", GroupList = [.. groupList] } };

    private static List<string> Names(FilterFeatureState state) => state.Filter.GroupList.Select(g => g.Name).ToList();

    #region -- Groups --

    [Fact]
    public void LoadFailed_EndsLoading_AndChangesNothingElse()
    {
        FilterFeatureState loading = new() { IsLoading = true };

        FilterFeatureState state = FilterFeatureReducers.ReduceLoadFailed(loading, new());

        Assert.False(state.IsLoading);
        Assert.Same(loading.Filter, state.Filter);
    }

    [Fact]
    public void SetGroup_NewID_Adds_AndSameID_Replaces()
    {
        FilterGroup a = Group("A");
        FilterFeatureState state = FilterFeatureReducers.ReduceSetGroup(StateOf(a), new(Group("B")));
        Assert.Equal(["A", "B"], Names(state));

        state = FilterFeatureReducers.ReduceSetGroup(state, new(a with { Name = "A2" }));
        Assert.Equal(["A2", "B"], Names(state));
    }

    [Fact]
    public void RemoveGroup_RemovesOnlyThatGroup_AndUnknownIDChangesNothing()
    {
        FilterGroup a = Group("A");
        FilterFeatureState state = StateOf(a, Group("B"));

        Assert.Equal(["B"], Names(FilterFeatureReducers.ReduceRemoveGroup(state, new(a.ID))));
        Assert.Equal(["A", "B"], Names(FilterFeatureReducers.ReduceRemoveGroup(state, new(Guid.NewGuid()))));
    }

    [Fact]
    public void CloneGroup_InsertsACopyAfterTheOriginal_WithNewIDsEverywhere()
    {
        FilterGroup a = Group("A", Block("b1", Rule()));
        FilterFeatureState state = FilterFeatureReducers.ReduceCloneGroup(StateOf(a, Group("B")), new(a.ID));

        Assert.Equal(["A", "A", "B"], Names(state));
        FilterGroup clone = state.Filter.GroupList[1];
        Assert.NotEqual(a.ID, clone.ID);
        Assert.NotEqual(a.BlockList[0].ID, clone.BlockList[0].ID);
        Assert.NotEqual(a.BlockList[0].RuleList[0].ID, clone.BlockList[0].RuleList[0].ID);
        Assert.Equal("b1", clone.BlockList[0].Name);
    }

    [Fact]
    public void CloneGroup_UnknownID_ChangesNothing()
    {
        FilterFeatureState state = StateOf(Group("A"));

        Assert.Same(state, FilterFeatureReducers.ReduceCloneGroup(state, new(Guid.NewGuid())));
    }

    [Theory]
    [InlineData(2, new[] { "B", "C", "A" })]
    [InlineData(1, new[] { "B", "A", "C" })]
    [InlineData(0, new[] { "A", "B", "C" })]
    [InlineData(3, new[] { "A", "B", "C" })]
    [InlineData(-1, new[] { "A", "B", "C" })]
    public void MoveGroupToIndex_MovesInRange_AndLeavesTheListWhenOutOfRangeOrUnchanged(int index, string[] expected)
    {
        FilterGroup a = Group("A");
        FilterFeatureState state = StateOf(a, Group("B"), Group("C"));

        Assert.Equal(expected, Names(FilterFeatureReducers.ReduceMoveGroupToIndex(state, new(a.ID, index))));
    }

    #endregion -- Groups --

    #region -- Blocks --

    private static List<string> BlockNames(FilterFeatureState state, Guid groupId) => state.Filter.GroupList.Single(g => g.ID == groupId).BlockList.Select(b => b.Name).ToList();

    [Fact]
    public void SetBlock_Adds_ThenReplacesByID()
    {
        FilterGroup g = Group("G", Block("b1"));
        FilterFeatureState state = FilterFeatureReducers.ReduceSetBlock(StateOf(g), new(g.ID, Block("b2")));
        Assert.Equal(["b1", "b2"], BlockNames(state, g.ID));

        state = FilterFeatureReducers.ReduceSetBlock(state, new(g.ID, g.BlockList[0] with { Name = "b1x" }));
        Assert.Equal(["b1x", "b2"], BlockNames(state, g.ID));
    }

    [Fact]
    public void RemoveBlock_CloneBlock_MoveBlock()
    {
        FilterBlock b1 = Block("b1", Rule());
        FilterGroup g = Group("G", b1, Block("b2"), Block("b3"));
        FilterFeatureState state = StateOf(g);

        Assert.Equal(["b2", "b3"], BlockNames(FilterFeatureReducers.ReduceRemoveBlock(state, new(g.ID, b1.ID)), g.ID));

        FilterFeatureState cloned = FilterFeatureReducers.ReduceCloneBlock(state, new(g.ID, b1.ID));
        Assert.Equal(["b1", "b1", "b2", "b3"], BlockNames(cloned, g.ID));
        FilterBlock clone = cloned.Filter.GroupList[0].BlockList[1];
        Assert.NotEqual(b1.ID, clone.ID);
        Assert.NotEqual(b1.RuleList[0].ID, clone.RuleList[0].ID);

        Assert.Equal(["b2", "b3", "b1"], BlockNames(FilterFeatureReducers.ReduceMoveBlock(state, new(g.ID, b1.ID, 2)), g.ID));
        Assert.Equal(["b1", "b2", "b3"], BlockNames(FilterFeatureReducers.ReduceMoveBlock(state, new(g.ID, b1.ID, 9)), g.ID));
    }

    [Fact]
    public void BlockActions_UnknownGroup_ChangeNothing()
    {
        FilterFeatureState state = StateOf(Group("G", Block("b1")));
        Guid unknown = Guid.NewGuid();

        Assert.Same(state, FilterFeatureReducers.ReduceSetBlock(state, new(unknown, Block("x"))));
        Assert.Same(state, FilterFeatureReducers.ReduceRemoveBlock(state, new(unknown, Guid.NewGuid())));
    }

    #endregion -- Blocks --

    #region -- Rules --

    [Fact]
    public void SetRule_Adds_ThenReplacesByID_RemoveRule_CloneRule_MoveRule()
    {
        FilterRule r1 = Rule();
        FilterBlock b = Block("b", r1);
        FilterGroup g = Group("G", b);
        FilterFeatureState state = StateOf(g);
        FilterRule r2 = Rule(FilterKeywordEnum.SetBackgroundColor);

        state = FilterFeatureReducers.ReduceSetRule(state, new(g.ID, b.ID, r2));
        Assert.Equal([r1.ID, r2.ID], state.Filter.GroupList[0].BlockList[0].RuleList.Select(r => r.ID));

        state = FilterFeatureReducers.ReduceSetRule(state, new(g.ID, b.ID, r2));
        Assert.Equal(2, state.Filter.GroupList[0].BlockList[0].RuleList.Count);

        FilterFeatureState cloned = FilterFeatureReducers.ReduceCloneRule(state, new(g.ID, b.ID, r1.ID));
        IReadOnlyList<FilterRule> list = cloned.Filter.GroupList[0].BlockList[0].RuleList;
        Assert.Equal(3, list.Count);
        Assert.Equal(r1.ID, list[0].ID);
        Assert.NotEqual(r1.ID, list[1].ID);
        Assert.Equal(r1.Keyword, list[1].Keyword);

        FilterFeatureState moved = FilterFeatureReducers.ReduceMoveRule(state, new(g.ID, b.ID, r1.ID, 1));
        Assert.Equal([r2.ID, r1.ID], moved.Filter.GroupList[0].BlockList[0].RuleList.Select(r => r.ID));

        FilterFeatureState removed = FilterFeatureReducers.ReduceRemoveRule(state, new(g.ID, b.ID, r1.ID));
        Assert.Equal([r2.ID], removed.Filter.GroupList[0].BlockList[0].RuleList.Select(r => r.ID));
    }

    [Fact]
    public void RuleActions_UnknownBlock_ChangeNothingInTheLists()
    {
        FilterBlock b = Block("b", Rule());
        FilterGroup g = Group("G", b);
        FilterFeatureState state = StateOf(g);

        FilterFeatureState result = FilterFeatureReducers.ReduceRemoveRule(state, new(g.ID, Guid.NewGuid(), b.RuleList[0].ID));

        Assert.Single(result.Filter.GroupList[0].BlockList[0].RuleList);
    }

    #endregion -- Rules --

    #region -- Colours --

    [Fact]
    public void SetColor_AddsUnderItsType_ThenReplacesByID_AndRemoveColorRemovesIt()
    {
        FilterFeatureState state = StateOf();
        FilterColor color = FilterColor.DefaultText with { ID = Guid.NewGuid() };

        state = FilterFeatureReducers.ReduceSetColor(state, new(FilterColorTypeEnum.Text, color));
        Assert.Contains(color, state.Filter.CustomColorCollection[FilterColorTypeEnum.Text]);

        state = FilterFeatureReducers.ReduceSetColor(state, new(FilterColorTypeEnum.Text, color));
        Assert.Single(state.Filter.CustomColorCollection[FilterColorTypeEnum.Text], c => c.ID == color.ID);

        state = FilterFeatureReducers.ReduceRemoveColor(state, new(FilterColorTypeEnum.Text, color.ID));
        Assert.DoesNotContain(state.Filter.CustomColorCollection[FilterColorTypeEnum.Text], c => c.ID == color.ID);
    }

    [Fact]
    public void MergeGroupAndColors_NewColourIsAddedWithANewID_AndTheRulesPointAtIt()
    {
        FilterColor incoming = FilterColor.DefaultText with { ID = Guid.NewGuid(), Red = 1, Green = 2, Blue = 3 };
        FilterRule rule = FilterRule.FromKeyword(FilterKeywordEnum.SetTextColor);
        ((FilterRule<FilterColor?>)rule).Value = incoming;
        FilterGroup group = Group("In", Block("b", rule));

        FilterFeatureState state = FilterFeatureReducers.OnMergeGroupAndColors(StateOf(), new(group, [new(FilterColorTypeEnum.Text, incoming)]));

        FilterColor added = state.Filter.CustomColorCollection[FilterColorTypeEnum.Text].Single(c => c.ValueEquals(incoming));
        Assert.NotEqual(incoming.ID, added.ID);
        FilterRule<FilterColor?> mapped = Assert.IsType<FilterRule<FilterColor?>>(state.Filter.GroupList.Single().BlockList[0].RuleList[0]);
        Assert.Equal(added.ID, mapped.Value!.ID);
    }

    [Fact]
    public void MergeGroupAndColors_ColourWithTheSameValueIsNotDuplicated_TheExistingOneIsUsed()
    {
        FilterColor existing = FilterColor.DefaultText with { ID = Guid.NewGuid(), Red = 9, Green = 9, Blue = 9 };
        FilterFeatureState start = FilterFeatureReducers.ReduceSetColor(StateOf(), new(FilterColorTypeEnum.Text, existing));
        FilterColor incoming = existing with { ID = Guid.NewGuid() };
        FilterRule rule = FilterRule.FromKeyword(FilterKeywordEnum.SetTextColor);
        ((FilterRule<FilterColor?>)rule).Value = incoming;

        FilterFeatureState state = FilterFeatureReducers.OnMergeGroupAndColors(start, new(Group("In", Block("b", rule)), [new(FilterColorTypeEnum.Text, incoming)]));

        Assert.Equal(start.Filter.CustomColorCollection[FilterColorTypeEnum.Text].Count, state.Filter.CustomColorCollection[FilterColorTypeEnum.Text].Count);
        Assert.Equal(existing.ID, ((FilterRule<FilterColor?>)state.Filter.GroupList.Single().BlockList[0].RuleList[0]).Value!.ID);
    }

    #endregion -- Colours --

    #region -- Files --

    [Fact]
    public void ImportFilterSuccess_ReplacesTheFilter_AndEndsLoading()
    {
        Filter other = new() { Name = "Other" };

        FilterFeatureState state = FilterFeatureReducers.ReduceImportFilterSuccess(new() { IsLoading = true }, new(other));

        Assert.Same(other, state.Filter);
        Assert.False(state.IsLoading);
    }

    [Fact]
    public void StartedFileActions_SetLoading_AndTheirSuccessActionsClearIt()
    {
        FilterFeatureState idle = new();
        FilterFeatureState loading = new() { IsLoading = true };

        Assert.True(FilterFeatureReducers.ReduceExportFilter(idle, new()).IsLoading);
        Assert.True(FilterFeatureReducers.ReduceImportFilter(idle, new()).IsLoading);
        Assert.True(FilterFeatureReducers.ReduceImportGroup(idle, new()).IsLoading);
        Assert.True(FilterFeatureReducers.ReduceExportGroup(idle, new(Guid.NewGuid())).IsLoading);
        Assert.True(FilterFeatureReducers.ReduceSaveFilter(idle, new()).IsLoading);
        Assert.False(FilterFeatureReducers.ReduceExportFilterSuccess(loading, new()).IsLoading);
        Assert.False(FilterFeatureReducers.ReduceImportGroupSuccess(loading, new()).IsLoading);
        Assert.False(FilterFeatureReducers.ReduceExportGroupSuccess(loading, new()).IsLoading);
        Assert.False(FilterFeatureReducers.ReduceSaveFilterSuccess(loading, new()).IsLoading);
    }

    #endregion -- Files --

    // A block imported into the filter it came from must not share its ID with the one it came from.
    [Fact]
    public void MergeBlock_AddsItToTheGroupAsANewBlock_AndReusesAColorOfTheSameValue()
    {
        FilterColor mine = new() { Name = "Mine", Red = 1, Green = 2, Blue = 3 };
        FilterColor theirs = new() { Name = "Theirs", Red = 1, Green = 2, Blue = 3 };
        FilterBlock block = FilterBlock.Default with { RuleList = [new FilterRule<FilterColor?> { Value = theirs }] };
        FilterGroup group = FilterGroup.Default with { BlockList = [block] };
        FilterFeatureState state = new() { Filter = new() { GroupList = [group], CustomColorCollection = new() { [FilterColorTypeEnum.Text] = [mine] } } };

        Filter result = FilterFeatureReducers.OnMergeBlockAndColors(state, new(group.ID, block, [new(FilterColorTypeEnum.Text, theirs)])).Filter;

        List<FilterBlock> blockList = result.GroupList[0].BlockList.ToList();
        Assert.Equal(2, blockList.Count);
        Assert.NotEqual(block.ID, blockList[1].ID);
        Assert.Equal(mine.ID, Assert.IsType<FilterRule<FilterColor?>>(Assert.Single(blockList[1].RuleList)).Value!.ID);
        Assert.Single(result.CustomColorCollection[FilterColorTypeEnum.Text]);
    }

    // A group imported into the filter it came from must not share IDs with the one it came from: the screen tells them apart by ID.
    [Fact]
    public void MergeGroup_ThatIsAlreadyInTheFilter_ComesInAsACopyWithNewIDs()
    {
        FilterGroup group = FilterGroup.Default with { BlockList = [FilterBlock.Default] };
        FilterFeatureState state = new() { Filter = new() { GroupList = [group] } };

        List<FilterGroup> result = FilterFeatureReducers.OnMergeGroupAndColors(state, new(group, [])).Filter.GroupList;

        Assert.Equal(2, result.Count);
        Assert.NotEqual(result[0].ID, result[1].ID);
        Assert.NotEqual(result[0].BlockList.First().ID, result[1].BlockList.First().ID);
    }

    [Fact]
    public void RemoveGroups_RemovesExactlyThose()
    {
        List<FilterGroup> groupList = [FilterGroup.Default, FilterGroup.Default, FilterGroup.Default];
        FilterFeatureState state = new() { Filter = new() { GroupList = groupList } };

        List<FilterGroup> result = FilterFeatureReducers.ReduceRemoveGroups(state, new([groupList[0].ID, groupList[2].ID])).Filter.GroupList;

        Assert.Equal(groupList[1].ID, Assert.Single(result).ID);
    }
}
