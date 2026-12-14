using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class GroupReducersTest
{
    private static readonly FilterBlock Block = FilterBlock.Default with { Name = "b1", RuleList = [FilterRule.Default] };
    private static readonly FilterGroup A = new() { Name = "A", BlockList = [Block] };
    private static readonly FilterGroup B = new() { Name = "B" };
    private static readonly FilterGroup C = new() { Name = "C" };
    private static readonly FilterState State = new() { Filter = new() { Name = "F", GroupList = [A, B, C] } };

    private static List<string> Names(FilterState state) => [.. state.Filter.GroupList.Select(x => x.Name)];

    // The groups that were not edited are the very same ones, and so are the colors.
    private static void AssertOthersUntouched(FilterState result, params FilterGroup[] otherList)
    {
        Assert.All(otherList, x => Assert.Contains(result.Filter.GroupList, y => ReferenceEquals(x, y)));
        Assert.Same(State.Filter.CustomColorCollection, result.Filter.CustomColorCollection);
    }

    [Fact]
    public void AddGroup_AddsANewGroupAtTheEnd()
    {
        FilterState result = GroupReducers.ReduceAddGroup(State, new());

        Assert.Equal(["A", "B", "C", "New group"], Names(result));
        AssertOthersUntouched(result, A, B, C);
    }

    [Fact]
    public void RenameGroup_RenamesThatGroup()
    {
        FilterState result = GroupReducers.ReduceRenameGroup(State, new(A.ID, "A2"));

        Assert.Equal(["A2", "B", "C"], Names(result));
        Assert.Same(A.BlockList, result.Filter.GroupList[0].BlockList);
        AssertOthersUntouched(result, B, C);
    }

    [Theory]
    [InlineData(2, new[] { "B", "C", "A" })]
    [InlineData(1, new[] { "B", "A", "C" })]
    public void MoveGroup_MovesToTheIndex(int index, string[] expected)
    {
        FilterState result = GroupReducers.ReduceMoveGroup(State, new(A.ID, index));

        Assert.Equal(expected, Names(result));
        AssertOthersUntouched(result, A, B, C);
    }

    [Fact]
    public void RemoveGroup_AndRemoveGroups_RemoveExactlyThose()
    {
        Assert.Equal(["A", "C"], Names(GroupReducers.ReduceRemoveGroup(State, new(B.ID))));

        FilterState result = GroupReducers.ReduceRemoveGroups(State, new([A.ID, C.ID]));

        Assert.Equal(["B"], Names(result));
        AssertOthersUntouched(result, B);
    }

    [Fact]
    public void CloneGroup_InsertsACopyAfterTheOriginal_WithNewIDsEverywhere()
    {
        FilterState result = GroupReducers.ReduceCloneGroup(State, new(A.ID));

        Assert.Equal(["A", "A", "B", "C"], Names(result));
        FilterGroup clone = result.Filter.GroupList[1];
        Assert.NotEqual(A.ID, clone.ID);
        Assert.NotEqual(Block.ID, clone.BlockList[0].ID);
        Assert.NotEqual(Block.RuleList[0].ID, clone.BlockList[0].RuleList[0].ID);
        Assert.Equal("b1", clone.BlockList[0].Name);
        AssertOthersUntouched(result, A, B, C);
    }

    [Fact]
    public void NothingToChange_GivesTheSameState()
    {
        Guid unknown = Guid.NewGuid();

        Assert.Same(State, GroupReducers.ReduceRenameGroup(State, new(A.ID, "A")));
        Assert.Same(State, GroupReducers.ReduceRenameGroup(State, new(unknown, "x")));
        Assert.Same(State, GroupReducers.ReduceMoveGroup(State, new(A.ID, 0)));
        Assert.Same(State, GroupReducers.ReduceMoveGroup(State, new(A.ID, 3)));
        Assert.Same(State, GroupReducers.ReduceMoveGroup(State, new(A.ID, -1)));
        Assert.Same(State, GroupReducers.ReduceMoveGroup(State, new(unknown, 1)));
        Assert.Same(State, GroupReducers.ReduceRemoveGroup(State, new(unknown)));
        Assert.Same(State, GroupReducers.ReduceRemoveGroups(State, new([])));
        Assert.Same(State, GroupReducers.ReduceRemoveGroups(State, new([unknown])));
        Assert.Same(State, GroupReducers.ReduceCloneGroup(State, new(unknown)));
    }
}
