using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Groups and filters changed on two devices, merged entry by entry.
public class LibraryEntryMergeTest
{
    private static readonly Guid A = new("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = new("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid C = new("00000000-0000-0000-0000-00000000000c");
    private static readonly Guid D = new("00000000-0000-0000-0000-00000000000d");

    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [A] };
    private static readonly Filter Filter = new() { Name = "F", GroupRefList = [new() { GroupID = A }] };

    [Fact]
    public void AddsAndRemovesFromBothSidesApply() => Assert.Equal([A, C, D], ListMerge.Of([A, B], [A, C], [A, B, D]));

    [Fact]
    public void AReorderOnOneSideWins_AndTheOthersAdditionKeepsItsPlace() => Assert.Equal([C, A, D, B], ListMerge.Of([A, B, C], [C, A, B], [A, D, B, C]));

    [Fact]
    public void DifferentReordersCannotMerge() => Assert.Null(ListMerge.Of([A, B, C], [B, A, C], [A, C, B]));

    [Fact]
    public void TheSameReorderMerges() => Assert.Equal([B, A], ListMerge.Of([A, B], [B, A], [B, A]));

    [Fact]
    public void AGroupTakesTheNameOfTheSideThatRenamed()
    {
        LibraryGroup? merged = LibraryEntryMerge.Group(Group, Group with { Name = "Mine" }, Group.WithBlockAdded(B));

        Assert.Equal("Mine", merged!.Name);
        Assert.Equal([A, B], merged.BlockIDList);
    }

    [Fact]
    public void AGroupRenamedDifferentlyCannotMerge() => Assert.Null(LibraryEntryMerge.Group(Group, Group with { Name = "Mine" }, Group with { Name = "Theirs" }));

    [Fact]
    public void AFilterSwitchFromOneSideApplies()
    {
        Filter? merged = LibraryEntryMerge.Filter(Filter, Filter.WithGroupAdded(B), Filter.WithGroupEnabled(A, false));

        Assert.Equal([(A, false), (B, true)], merged!.GroupRefList.Select(x => (x.GroupID, x.IsEnabled)));
    }

    [Fact]
    public void AGroupAddedByBothWithAnotherSwitchCannotMerge()
    {
        Assert.Null(LibraryEntryMerge.Filter(Filter, Filter.WithGroupAdded(B), Filter.WithGroupAdded(B).WithGroupEnabled(B, false)));
    }
}
