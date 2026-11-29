using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class RowSelectionTest
{
    private static List<Guid> NewKeyList(int count) => [.. Enumerable.Range(0, count).Select(_ => Guid.CreateVersion7())];

    [Fact]
    public void Toggle_TicksAnUntickedKey_AndUnticksATickedOne()
    {
        Guid key = Guid.CreateVersion7();

        RowSelection ticked = RowSelection.Empty.Toggle(key);
        Assert.True(ticked.Contains(key));
        Assert.Equal(1, ticked.Count);

        Assert.False(ticked.Toggle(key).Contains(key));
    }

    [Fact]
    public void Toggle_ReturnsTheSameInstance_WhenTheLimitIsFull()
    {
        RowSelection full = RowSelection.Of(NewKeyList(2), limit: 2);

        Assert.Same(full, full.Toggle(Guid.CreateVersion7()));
    }

    [Fact]
    public void Toggle_AtTheLimit_IgnoresATick_ButAllowsAnUntick()
    {
        List<Guid> keyList = NewKeyList(2);
        RowSelection full = RowSelection.Of(keyList, limit: 2);

        Assert.Equal(2, full.Toggle(Guid.CreateVersion7()).Count);
        Assert.Equal(1, full.Toggle(keyList[0]).Count);
    }

    [Fact]
    public void ToggleAll_WithNoneTicked_TicksEveryShownKey()
    {
        List<Guid> shown = NewKeyList(3);

        RowSelection selection = RowSelection.Empty.ToggleAll(shown);

        Assert.All(shown, key => Assert.True(selection.Contains(key)));
    }

    [Fact]
    public void ToggleAll_WithSomeTicked_TicksTheRest()
    {
        List<Guid> shown = NewKeyList(3);

        RowSelection selection = RowSelection.Of([shown[1]]).ToggleAll(shown);

        Assert.Equal(3, selection.Count);
    }

    [Fact]
    public void ToggleAll_WithAllShownTicked_UnticksTheShownOnes()
    {
        List<Guid> shown = NewKeyList(3);

        RowSelection selection = RowSelection.Of(shown).ToggleAll(shown);

        Assert.Equal(0, selection.Count);
    }

    [Fact]
    public void ToggleAll_KeepsHiddenTicks_BothWays()
    {
        List<Guid> shown = NewKeyList(2);
        Guid hidden = Guid.CreateVersion7();

        RowSelection ticked = RowSelection.Of([hidden]).ToggleAll(shown);
        Assert.True(ticked.Contains(hidden));
        Assert.Equal(3, ticked.Count);

        RowSelection unticked = ticked.ToggleAll(shown);
        Assert.True(unticked.Contains(hidden));
        Assert.Equal(1, unticked.Count);
    }

    [Fact]
    public void ToggleAll_AtTheLimit_TicksInOrderUntilFull()
    {
        List<Guid> shown = NewKeyList(5);
        Guid elsewhere = Guid.CreateVersion7();

        RowSelection selection = RowSelection.Of([elsewhere], limit: 3).ToggleAll(shown);

        Assert.Equal(3, selection.Count);
        Assert.True(selection.Contains(shown[0]));
        Assert.True(selection.Contains(shown[1]));
        Assert.False(selection.Contains(shown[2]));
    }

    [Fact]
    public void ToggleAll_WithNoShownKeys_ChangesNothing()
    {
        RowSelection selection = RowSelection.Of(NewKeyList(2));

        Assert.Equal(2, selection.ToggleAll([]).Count);
        Assert.Equal(0, RowSelection.Empty.ToggleAll([]).Count);
    }

    [Fact]
    public void ToggleAll_WithDuplicateShownKeys_CountsAKeyOnce()
    {
        Guid key = Guid.CreateVersion7();

        RowSelection selection = RowSelection.WithLimit(1).ToggleAll([key, key]);

        Assert.Equal(1, selection.Count);
    }

    [Fact]
    public void IsAllSelected_IsFalseForAnEmptyList()
    {
        Assert.False(RowSelection.Empty.IsAllSelected([]));
        Assert.False(RowSelection.Of(NewKeyList(2)).IsAllSelected([]));
    }

    [Fact]
    public void IsAllSelected_IsTrueOnlyWhenEveryShownKeyIsTicked()
    {
        List<Guid> shown = NewKeyList(3);

        Assert.False(RowSelection.Of(shown.Take(2)).IsAllSelected(shown));
        Assert.True(RowSelection.Of(shown).IsAllSelected(shown));
        Assert.True(RowSelection.Of([.. shown, Guid.CreateVersion7()]).IsAllSelected(shown));
    }

    [Fact]
    public void HiddenCount_CountsTickedKeysThatAreNotShown()
    {
        List<Guid> shown = NewKeyList(2);

        Assert.Equal(2, RowSelection.Of([shown[0], .. NewKeyList(2)]).HiddenCount(shown));
        Assert.Equal(0, RowSelection.Empty.HiddenCount(shown));
    }

    [Fact]
    public void OrderedKeyList_FollowsTheOrderShown_NotTheOrderOfTheTicks_AndPutsHiddenKeysLast()
    {
        List<Guid> shown = NewKeyList(3);
        Guid hidden = Guid.CreateVersion7();

        RowSelection selection = RowSelection.Empty.Toggle(hidden).Toggle(shown[2]).Toggle(shown[0]);

        Assert.Equal([shown[0], shown[2], hidden], selection.OrderedKeyList(shown));
        Assert.Empty(RowSelection.Empty.OrderedKeyList(shown));
    }

    [Fact]
    public void Keep_DropsKeysThatAreGone_AndKeepsTheLimit()
    {
        List<Guid> keyList = NewKeyList(3);

        RowSelection kept = RowSelection.Of(keyList, limit: 5).Keep([keyList[0], keyList[1]]);

        Assert.Equal(2, kept.Count);
        Assert.False(kept.Contains(keyList[2]));
        Assert.Equal(5, kept.Limit);
    }

    [Fact]
    public void Clear_EmptiesTheSelection_AndKeepsTheLimit()
    {
        RowSelection cleared = RowSelection.Of(NewKeyList(3), limit: 5).Clear();

        Assert.Equal(0, cleared.Count);
        Assert.Equal(5, cleared.Limit);
    }

    [Fact]
    public void Room_CountsDown_NeverBelowZero_AndIsNullWithoutALimit()
    {
        Assert.Null(RowSelection.Empty.Room);
        Assert.Equal(1000, RowSelection.WithLimit(1000).Room);
        Assert.Equal(997, RowSelection.Of(NewKeyList(3), limit: 1000).Room);
        Assert.Equal(0, RowSelection.Of(NewKeyList(1200), limit: 1000).Room);
    }

    [Fact]
    public void NewKeyCount_CountsDistinctUntickedKeys()
    {
        List<Guid> ticked = NewKeyList(2);
        Guid fresh = Guid.CreateVersion7();

        Assert.Equal(1, RowSelection.Of(ticked).NewKeyCount([ticked[0], fresh, fresh]));
    }

    [Fact]
    public void CanAdd_IsFalseOnlyWhenTheNewKeysPassTheRoom()
    {
        List<Guid> ticked = NewKeyList(990);
        RowSelection selection = RowSelection.Of(ticked, limit: 1000);

        Assert.True(selection.CanAdd([.. ticked, .. NewKeyList(10)]));
        Assert.False(selection.CanAdd(NewKeyList(11)));
        Assert.True(RowSelection.Empty.CanAdd(NewKeyList(5000)));
    }
}
