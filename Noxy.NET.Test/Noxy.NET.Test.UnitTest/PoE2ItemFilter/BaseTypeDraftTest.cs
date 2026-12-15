using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The choices in the base-type dialog, before Apply: nothing reaches the block until then.
public class BaseTypeDraftTest
{
    private static IEnumerable<string> CategoryNames(IReadOnlyList<BaseTypeCategory> list) => list.Select(x => x.Name);

    [Fact]
    public void ItStartsFromTheBlocksBaseTypes_AndDoesNotChangeTheSetItWasGiven()
    {
        HashSet<BaseType> original = [Warden];

        BaseTypeDraft draft = new(original);
        draft.Toggle(Orb, true);

        Assert.True(draft.IsSelected(Warden));
        Assert.Single(original);
    }

    [Fact]
    public void Toggle_AddsAndRemoves()
    {
        BaseTypeDraft draft = new([]);

        draft.Toggle(Orb, true);
        Assert.True(draft.IsSelected(Orb));

        draft.Toggle(Orb, false);
        Assert.False(draft.IsSelected(Orb));
    }

    [Fact]
    public void SetAll_SelectsOrClearsEveryItemGiven_AndLeavesTheRest()
    {
        BaseTypeDraft draft = new([Orb]);
        BaseType[] bows = [Warden, Short];

        draft.SetAll(bows, true);
        Assert.Equal(2, draft.CountSelected(bows));
        Assert.True(draft.IsSelected(Orb));

        draft.SetAll(bows, false);
        Assert.Equal(0, draft.CountSelected(bows));
        Assert.True(draft.IsSelected(Orb));
    }

    [Fact]
    public void Reset_ClearsEverything()
    {
        BaseTypeDraft draft = new([Warden, Orb]);

        draft.Reset();

        Assert.Empty(draft.Selected);
    }

    [Fact]
    public void Filter_KeepsOnlyCategoriesWithAMatch_IgnoringCase()
    {
        BaseTypeDraft draft = new([]) { Search = "BOW" };

        BaseTypeCategory category = Assert.Single(draft.Filter(Data));

        Assert.Equal("Bows", category.Name);
        Assert.Equal([Warden, Short], category.BaseTypeList);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Filter_WithNoSearch_KeepsEveryCurrentItem(string? search)
    {
        BaseTypeDraft draft = new([]) { Search = search };

        Assert.Equal(["Bows", "Currency"], CategoryNames(draft.Filter(Data)));
    }

    [Fact]
    public void Filter_WithNoMatch_IsEmpty()
    {
        BaseTypeDraft draft = new([]) { Search = "zzz" };

        Assert.Empty(draft.Filter(Data));
    }

    [Fact]
    public void Filter_HidesOutdatedItemsNotSelected()
    {
        BaseTypeDraft draft = new([]);

        Assert.DoesNotContain(draft.Filter(Data).SelectMany(x => x.BaseTypeList), x => x.Equals(Old) || x.Equals(Relic));
    }

    // Unticked by mistake, it can be ticked again until the dialog closes.
    [Fact]
    public void Filter_KeepsASelectedOutdatedItemAfterUnchecking()
    {
        BaseTypeDraft draft = new([Old]);

        draft.Toggle(Old, false);

        Assert.Contains(Old, draft.Filter(Data)[0].BaseTypeList);
    }

    [Fact]
    public void Filter_ListsUnknownIdsLast()
    {
        BaseType unknown = Data.Get(Guid.NewGuid());
        BaseTypeDraft draft = new([unknown]);

        BaseTypeCategory last = draft.Filter(Data)[^1];

        Assert.Equal("Unknown", last.Name);
        Assert.Equal([unknown], last.BaseTypeList);
    }

    // A removed item cannot be picked anew, so "Select all" does not bring back one that was swapped out.
    [Fact]
    public void SetAll_DoesNotSelectOutdatedItems_ButClearsThem()
    {
        BaseTypeDraft draft = new([Old]);
        draft.Swap(Old);
        BaseType[] bows = [Warden, Short, Old];

        draft.SetAll(bows, true);
        Assert.False(draft.IsSelected(Old));
        Assert.Equal(2, draft.CountSelected(bows));

        draft.Toggle(Old, true);
        draft.SetAll(bows, false);
        Assert.Equal(0, draft.CountSelected(bows));
    }

    [Fact]
    public void Swap_ReplacesTheItem()
    {
        BaseTypeDraft draft = new([Old, Orb]);

        draft.Swap(Old);

        Assert.Equal([Warden, Orb], draft.Selected.OrderBy(x => x.Equals(Orb)));
    }

    [Fact]
    public void Swap_ToAnItemAlreadySelected_KeepsItOnce()
    {
        BaseTypeDraft draft = new([Old, Warden]);

        draft.Swap(Old);

        Assert.Equal([Warden], draft.Selected);
    }

    [Fact]
    public void Swap_WithoutReplacement_ChangesNothing()
    {
        BaseTypeDraft draft = new([Relic]);

        draft.Swap(Relic);

        Assert.Equal([Relic], draft.Selected);
    }
}
