using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the screens read from the filter. A selection that is not the same instance as before counts as changed, and redraws whoever shows it.
public class FilterSelectorTest
{
    private static readonly FilterBlock BlockA = FilterBlock.Default;
    private static readonly FilterGroup GroupA = FilterGroup.Default with { BlockList = [BlockA] };
    private static readonly FilterGroup GroupB = FilterGroup.Default;
    private static readonly FilterState State = new() { Filter = new() { Name = "F", GroupList = [GroupA, GroupB] } };

    [Fact]
    public void WhatIsNotInTheFilter_IsNothing()
    {
        Assert.Null(FilterSelectors.SelectGroup(Guid.NewGuid())(State));
        Assert.Null(FilterSelectors.SelectBlock(GroupA.ID, Guid.NewGuid())(State));
        Assert.Null(FilterSelectors.SelectBlock(Guid.NewGuid(), BlockA.ID)(State));
    }

    [Fact]
    public void WhatIsInTheFilter_IsTheFiltersOwnInstance()
    {
        Assert.Same(State.Filter.GroupList[0], FilterSelectors.SelectGroup(GroupA.ID)(State));
        Assert.Same(State.Filter.GroupList[0].BlockList[0], FilterSelectors.SelectBlock(GroupA.ID, BlockA.ID)(State));
    }

    [Fact]
    public void AnEditElsewhere_ChangesNoSelection()
    {
        FilterState other = State with { Filter = State.Filter with { Name = "renamed" } };

        Assert.Same(FilterSelectors.SelectGroup(GroupA.ID)(State), FilterSelectors.SelectGroup(GroupA.ID)(other));
        Assert.Same(FilterSelectors.SelectBlock(GroupA.ID, BlockA.ID)(State), FilterSelectors.SelectBlock(GroupA.ID, BlockA.ID)(other));
        Assert.Same(FilterSelectors.SelectColorCollection()(State), FilterSelectors.SelectColorCollection()(other));
        Assert.Same(FilterSelectors.SelectColorList(FilterColorTypeEnum.Text)(State), FilterSelectors.SelectColorList(FilterColorTypeEnum.Text)(other));
        Assert.True(FilterSelectors.IsSameList(FilterSelectors.SelectGroupIDList()(State), FilterSelectors.SelectGroupIDList()(other)));
    }

    [Fact]
    public void GroupIDList_InAnotherOrder_IsAnotherList()
    {
        FilterState swapped = State with { Filter = State.Filter with { GroupList = [GroupB, GroupA] } };

        Assert.Equal([GroupB.ID, GroupA.ID], FilterSelectors.SelectGroupIDList()(swapped));
        Assert.False(FilterSelectors.IsSameList(FilterSelectors.SelectGroupIDList()(State), FilterSelectors.SelectGroupIDList()(swapped)));
    }
}
