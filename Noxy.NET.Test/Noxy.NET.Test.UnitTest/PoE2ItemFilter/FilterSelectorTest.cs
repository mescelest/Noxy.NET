using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the shell asks the filter: whether a group is there, and which group a selected block is in.
public class FilterSelectorTest
{
    private static readonly FilterBlock BlockA = FilterBlock.Default;
    private static readonly FilterBlock BlockB = FilterBlock.Default;
    private static readonly FilterGroup GroupA = FilterGroup.Default with { BlockList = [BlockA] };
    private static readonly FilterGroup GroupB = FilterGroup.Default with { BlockList = [BlockB] };

    private static FilterFeatureState StateOf(params FilterGroup[] groupList)
    {
        return new() { Filter = new() { Name = "F", GroupList = [.. groupList] } };
    }

    [Fact]
    public void GroupExists_IsTrueForAGroupOfTheFilter_AndFalseForAnotherId()
    {
        FilterFeatureState state = StateOf(GroupA);

        Assert.True(FilterFeatureState.SelectGroupExists(GroupA.ID)(state));
        Assert.False(FilterFeatureState.SelectGroupExists(Guid.NewGuid())(state));
    }
}
