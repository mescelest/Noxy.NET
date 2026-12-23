using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The library as last seen from the server, changed here (mine) and elsewhere (theirs).
public class LibraryMergerTest
{
    private static readonly FilterBlock BlockA = new() { Name = "A" };
    private static readonly FilterBlock BlockB = new() { Name = "B" };
    private static readonly LibraryGroup Group = new() { Name = "Group", BlockIDList = [BlockA.ID] };
    private static readonly Library Base = new Library().WithBlock(BlockA).WithBlock(BlockB).WithGroup(Group);

    private readonly LibraryItemCodec _codec = new(new FakeBaseTypeCatalog(SampleGameData.Seed));

    private static Library Renamed(Library library, Guid blockID, string name) => library.WithBlock(blockID, x => x with { Name = name });

    private MergeResult Merge(Library mine, Library theirs, Dictionary<MergeStamp, MergeChoiceEnum>? answers = null, Library? before = null)
    {
        return new LibraryMerger(_codec).Merge(_codec.ToItems(before ?? Base), _codec.ToItems(mine), _codec.ToItems(theirs), answers);
    }

    private Library Merged(Library mine, Library theirs, Dictionary<MergeStamp, MergeChoiceEnum>? answers = null, Library? before = null)
    {
        MergeResult result = Merge(mine, theirs, answers, before);
        Assert.Empty(result.ConflictList);

        return _codec.FromItems(result.ItemList);
    }

    private Dictionary<MergeStamp, MergeChoiceEnum> Answer(Library mine, Library theirs, MergeChoiceEnum choice, Library? before = null)
    {
        return Merge(mine, theirs, null, before).ConflictList.ToDictionary(x => x.Stamp, _ => choice);
    }

    private static IEnumerable<string> BlockNames(Library library) => library.BlockList.Select(x => x.Name).Order();

    [Fact]
    public void ChangesToDifferentItems_AreBothKept()
    {
        Library merged = Merged(Renamed(Base, BlockA.ID, "Mine"), Renamed(Base, BlockB.ID, "Theirs"));

        Assert.Equal(["Mine", "Theirs"], BlockNames(merged));
    }

    [Fact]
    public void TheSameChangeOnBoth_AsksNothing()
    {
        Assert.Equal(["B", "Same"], BlockNames(Merged(Renamed(Base, BlockA.ID, "Same"), Renamed(Base, BlockA.ID, "Same"))));
    }

    [Fact]
    public void ADeleteOnOneSide_AndNothingOnTheOther_Deletes()
    {
        Assert.Equal(["A"], BlockNames(Merged(Base.WithoutBlock(BlockB.ID), Base)));
        Assert.Equal(["A"], BlockNames(Merged(Base, Base.WithoutBlock(BlockB.ID))));
    }

    [Fact]
    public void ABlockChangedOnBoth_IsAsked()
    {
        MergeConflict conflict = Assert.Single(Merge(Renamed(Base, BlockA.ID, "Mine"), Renamed(Base, BlockA.ID, "Theirs")).ConflictList);

        Assert.Equal((MergeConflictEnum.BothChanged, true), (conflict.Reason, conflict.CanKeepBoth));
        Assert.Equal(new(LibraryItemKindEnum.Block, BlockA.ID), conflict.Stamp.Key);
        Assert.Equal(DiffChangeEnum.Changed, Assert.Single(conflict.MineList).Change);
        Assert.Equal(DiffChangeEnum.Changed, Assert.Single(conflict.TheirsList).Change);
    }

    [Fact]
    public void ChangedHereDeletedThere_IsAsked()
    {
        MergeConflict conflict = Assert.Single(Merge(Renamed(Base, BlockB.ID, "Mine"), Base.WithoutBlock(BlockB.ID)).ConflictList);

        Assert.Equal((MergeConflictEnum.DeletedThere, false), (conflict.Reason, conflict.CanKeepBoth));
        Assert.Equal(DiffChangeEnum.Removed, Assert.Single(conflict.TheirsList).Change);
    }

    [Theory]
    [InlineData(MergeChoiceEnum.Mine, new[] { "B", "Mine" })]
    [InlineData(MergeChoiceEnum.Theirs, new[] { "B", "Theirs" })]
    [InlineData(MergeChoiceEnum.Both, new[] { "B", "Mine (copy)", "Theirs" })]
    public void AnAnswer_Settles(MergeChoiceEnum choice, string[] expected)
    {
        Library mine = Renamed(Base, BlockA.ID, "Mine");
        Library theirs = Renamed(Base, BlockA.ID, "Theirs");

        Library merged = Merged(mine, theirs, Answer(mine, theirs, choice));

        Assert.Equal(expected, BlockNames(merged));
        Assert.Equal(merged.BlockList.Count, merged.BlockList.Select(x => x.ID).Distinct().Count());
    }

    [Fact]
    public void AnAnswerForAnotherVersion_IsAskedAgain()
    {
        Library mine = Renamed(Base, BlockA.ID, "Mine");
        Dictionary<MergeStamp, MergeChoiceEnum> answers = Answer(mine, Renamed(Base, BlockA.ID, "Theirs"), MergeChoiceEnum.Mine);

        Assert.Single(Merge(mine, Renamed(Base, BlockA.ID, "Theirs again"), answers).ConflictList);
    }

    [Fact]
    public void GroupsChangedOnBoth_MergeByEntry()
    {
        Library merged = Merged(Base.WithGroup(Group with { Name = "Mine" }), Base.WithGroup(Group.WithBlockAdded(BlockB.ID)));

        LibraryGroup group = Assert.Single(merged.GroupList);
        Assert.Equal("Mine", group.Name);
        Assert.Equal([BlockA.ID, BlockB.ID], group.BlockIDList);
    }

    [Fact]
    public void ALinkChangedOnBoth_TakesTheLaterVersion()
    {
        LibraryLink link = new() { Version = 1, RootKind = LibraryItemKindEnum.Block, RootID = BlockA.ID };
        Library before = Base.WithLink(link);

        Library merged = Merged(before.WithLink(link with { Version = 3 }), before.WithLink(link with { Version = 2 }), before: before);

        Assert.Equal(3, Assert.Single(merged.LinkList).Version);
    }

    [Fact]
    public void AnUnsubscribe_BeatsAnUpdate()
    {
        LibraryLink link = new() { Version = 1, RootKind = LibraryItemKindEnum.Block, RootID = BlockA.ID };
        Library before = Base.WithLink(link);

        Assert.Empty(Merged(before.WithoutLink(link.ID), before.WithLink(link with { Version = 2 }), before: before).LinkList);
    }

    // BlockB is deleted on one side while the other puts it in the group.
    private static readonly Library Using = Base.WithGroup(Group.WithBlockAdded(BlockB.ID));

    [Fact]
    public void ABlockDeletedThere_ButAddedToAGroupHere_IsAsked()
    {
        MergeConflict conflict = Assert.Single(Merge(Using, Base.WithoutBlock(BlockB.ID)).ConflictList);

        Assert.Equal((new LibraryItemKey(LibraryItemKindEnum.Block, BlockB.ID), MergeConflictEnum.DeletedThere), (conflict.Stamp.Key, conflict.Reason));
        Assert.Equal(["Group"], conflict.UsedByList);
        Assert.Equal(DiffChangeEnum.Removed, Assert.Single(conflict.TheirsList).Change);
    }

    [Fact]
    public void KeepingIt_LeavesTheBlockInTheGroup()
    {
        Library theirs = Base.WithoutBlock(BlockB.ID);

        Library merged = Merged(Using, theirs, Answer(Using, theirs, MergeChoiceEnum.Mine));

        Assert.Equal(["A", "B"], BlockNames(merged));
        Assert.Equal([BlockA.ID, BlockB.ID], merged.GroupList[0].BlockIDList);
    }

    [Fact]
    public void DeletingIt_TakesItOutOfTheGroup()
    {
        Library theirs = Base.WithoutBlock(BlockB.ID);

        Library merged = Merged(Using, theirs, Answer(Using, theirs, MergeChoiceEnum.Theirs));

        Assert.Equal(["A"], BlockNames(merged));
        Assert.Equal([BlockA.ID], merged.GroupList[0].BlockIDList);
    }

    [Fact]
    public void AColorDeletedHere_ButSetOnABlockThere_IsAsked()
    {
        FilterColor color = new() { Name = "Red" };
        Library before = Base.WithColor(FilterColorTypeEnum.Text, color);
        Library mine = before.WithoutColor(color.ID);
        Library theirs = before.WithBlock(BlockA.WithColorRef(FilterKeywordEnum.SetTextColor, color.ID));

        MergeConflict conflict = Assert.Single(Merge(mine, theirs, before: before).ConflictList);
        Assert.Equal((MergeConflictEnum.DeletedHere, "Red"), (conflict.Reason, conflict.Name));
        Assert.Equal(["A"], conflict.UsedByList);

        Library deleted = Merged(mine, theirs, Answer(mine, theirs, MergeChoiceEnum.Mine, before), before);
        Assert.Empty(deleted.AllColors);
        Assert.Empty(deleted.BlockList.Single(x => x.Name == "A").RuleList);
    }

    [Fact]
    public void ANewGroupWithADeletedBlock_AsksAboutTheBlock()
    {
        Library mine = Base.WithGroup(new LibraryGroup { Name = "New", BlockIDList = [BlockB.ID] });

        MergeConflict conflict = Assert.Single(Merge(mine, Base.WithoutBlock(BlockB.ID)).ConflictList);

        Assert.Equal(["New"], conflict.UsedByList);
    }

    [Fact]
    public void AnOrdinaryDelete_AsksNothing()
    {
        Assert.Empty(Merge(Using.WithoutBlock(BlockB.ID), Using, before: Using).ConflictList);
        Assert.Empty(Merge(Using, Using.WithoutBlock(BlockB.ID), before: Using).ConflictList);
    }

    private static readonly FilterBlock BlockC = new() { Name = "C" };
    private static readonly FilterBlock BlockD = new() { Name = "D" };
    private static readonly Guid LinkID = Guid.CreateVersion7();

    // The subscribed group at a version: its blocks, and the link that holds them.
    private static Library Subscribed(int version, params FilterBlock[] blockList)
    {
        LibraryGroup group = Group with { BlockIDList = [.. blockList.Select(x => x.ID)] };
        LibraryLink link = new()
        {
            ID = LinkID,
            Version = version,
            Role = PublicationRoleEnum.Subscriber,
            RootKind = LibraryItemKindEnum.Group,
            RootID = group.ID,
            ItemList = [new(LibraryItemKindEnum.Group, group.ID), .. blockList.Select(x => new LibraryItemKey(LibraryItemKindEnum.Block, x.ID))]
        };

        return blockList.Aggregate(new Library(), (library, block) => library.WithBlock(block)).WithGroup(group).WithLink(link);
    }

    [Fact]
    public void TwoAcceptedVersions_TakeTheLaterOne_Whole()
    {
        Library before = Subscribed(1, BlockA);

        Library merged = Merged(Subscribed(3, BlockA with { Name = "A3" }, BlockD), Subscribed(2, BlockA with { Name = "A2" }, BlockC), before: before);

        Assert.Equal(["A3", "D"], BlockNames(merged));
        Assert.Equal([BlockA.ID, BlockD.ID], merged.GroupList[0].BlockIDList);
        Assert.Equal(3, Assert.Single(merged.LinkList).Version);
    }

    [Fact]
    public void WhatTheLaterVersionDropped_StaysWhileAGroupOfMineUsesIt()
    {
        LibraryGroup own = new() { Name = "Own", BlockIDList = [BlockC.ID] };

        Library merged = Merged(Subscribed(3, BlockA, BlockD), Subscribed(2, BlockA, BlockC).WithGroup(own), before: Subscribed(1, BlockA));

        Assert.Equal(["A", "C", "D"], BlockNames(merged));
    }
}
