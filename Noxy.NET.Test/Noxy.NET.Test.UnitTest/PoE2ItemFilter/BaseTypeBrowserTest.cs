using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the Base types tab of a block offers and has chosen.
public class BaseTypeBrowserTest
{
    private static IEnumerable<string> CategoryNames(IReadOnlyList<BaseTypeCategory> list) => list.Select(x => x.Name);

    [Fact]
    public void ItStartsFromTheBlocksBaseTypes_AndDoesNotChangeTheSetItWasGiven()
    {
        HashSet<BaseType> original = [Warden];

        BaseTypeBrowser browser = new(original);
        browser.Toggle(Orb, true);

        Assert.True(browser.IsSelected(Warden));
        Assert.Single(original);
    }

    [Fact]
    public void Toggle_AddsAndRemoves()
    {
        BaseTypeBrowser browser = new([]);

        browser.Toggle(Orb, true);
        Assert.True(browser.IsSelected(Orb));

        browser.Toggle(Orb, false);
        Assert.False(browser.IsSelected(Orb));
    }

    [Fact]
    public void SetAll_SelectsOrClearsEveryItemGiven_AndLeavesTheRest()
    {
        BaseTypeBrowser browser = new([Orb]);
        BaseType[] bows = [Warden, Short];

        browser.SetAll(bows, true);
        Assert.Equal(2, browser.CountSelected(bows));
        Assert.True(browser.IsSelected(Orb));

        browser.SetAll(bows, false);
        Assert.Equal(0, browser.CountSelected(bows));
        Assert.True(browser.IsSelected(Orb));
    }

    [Fact]
    public void Reset_ClearsEverything()
    {
        BaseTypeBrowser browser = new([Warden, Orb]);

        browser.Reset();

        Assert.Empty(browser.Selected);
    }

    [Fact]
    public void Filter_KeepsOnlyCategoriesWithAMatch_IgnoringCase()
    {
        BaseTypeBrowser browser = new([]) { Search = "BOW" };

        BaseTypeCategory category = Assert.Single(browser.Filter(Data));

        Assert.Equal("Bows", category.Name);
        Assert.Equal([Warden, Short], category.BaseTypeList);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Filter_WithNoSearch_KeepsEveryCurrentItem(string? search)
    {
        BaseTypeBrowser browser = new([]) { Search = search };

        Assert.Equal(["Bows", "Currency"], CategoryNames(browser.Filter(Data)));
    }

    [Fact]
    public void Filter_WithNoMatch_IsEmpty()
    {
        BaseTypeBrowser browser = new([]) { Search = "zzz" };

        Assert.Empty(browser.Filter(Data));
    }

    [Fact]
    public void Filter_HidesOutdatedItemsNotSelected()
    {
        BaseTypeBrowser browser = new([]);

        Assert.DoesNotContain(browser.Filter(Data).SelectMany(x => x.BaseTypeList), x => x.Equals(Old) || x.Equals(Relic));
    }

    // Unticked by mistake, it can be ticked again until the tab is left.
    [Fact]
    public void Filter_KeepsASelectedOutdatedItemAfterUnchecking()
    {
        BaseTypeBrowser browser = new([Old]);

        browser.Toggle(Old, false);

        Assert.Contains(Old, browser.Filter(Data)[0].BaseTypeList);
    }

    // It exists and a filter can match it, but it is only there if a player drops it: the list leaves it out, and a category with nothing else, until it is unhidden.
    [Fact]
    public void Filter_HidesUndroppableItemsWhileTheyAreHidden()
    {
        GameTerm dropped = new(Guid.NewGuid(), GameTermKindEnum.BaseType, "Omen of Light");
        GameTerm undroppable = new(Guid.NewGuid(), GameTermKindEnum.BaseType, "Omen of Chaotic Rarity", IsDroppable: false);
        GameData data = new([dropped, undroppable], [new GameCategory("Omens", [dropped.ID, undroppable.ID])]);

        BaseTypeBrowser browser = new([]);
        Assert.Equal([dropped.ID], browser.Filter(data)[0].BaseTypeList.Select(x => x.ID));

        browser.HideUndroppable = false;
        Assert.Equal([dropped.ID, undroppable.ID], browser.Filter(data)[0].BaseTypeList.Select(x => x.ID));
    }

    [Fact]
    public void Filter_KeepsAnUndroppableItemTheBlockUses()
    {
        GameTerm undroppable = new(Guid.NewGuid(), GameTermKindEnum.BaseType, "Omen of Chaotic Rarity", IsDroppable: false);
        GameData data = new([undroppable], [new GameCategory("Omens", [undroppable.ID])]);

        BaseTypeBrowser browser = new([data.Get(undroppable.ID)]);

        Assert.Single(browser.Filter(data)[0].BaseTypeList);
        Assert.False(browser.Filter(data)[0].BaseTypeList[0].IsOutdated);
    }

    [Fact]
    public void Filter_ListsUnknownIdsLast()
    {
        BaseType unknown = Data.Get(Guid.NewGuid());
        BaseTypeBrowser browser = new([unknown]);

        BaseTypeCategory last = browser.Filter(Data)[^1];

        Assert.Equal("Unknown", last.Name);
        Assert.Equal([unknown], last.BaseTypeList);
    }

    // A removed item cannot be picked anew, so "Select all" does not bring back one that was swapped out.
    [Fact]
    public void SetAll_DoesNotSelectOutdatedItems_ButClearsThem()
    {
        BaseTypeBrowser browser = new([Old]);
        browser.Swap(Old);
        BaseType[] bows = [Warden, Short, Old];

        browser.SetAll(bows, true);
        Assert.False(browser.IsSelected(Old));
        Assert.Equal(2, browser.CountSelected(bows));

        browser.Toggle(Old, true);
        browser.SetAll(bows, false);
        Assert.Equal(0, browser.CountSelected(bows));
    }

    [Fact]
    public void Swap_ReplacesTheItem()
    {
        BaseTypeBrowser browser = new([Old, Orb]);

        browser.Swap(Old);

        Assert.Equal([Warden, Orb], browser.Selected.OrderBy(x => x.Equals(Orb)));
    }

    [Fact]
    public void Swap_ToAnItemAlreadySelected_KeepsItOnce()
    {
        BaseTypeBrowser browser = new([Old, Warden]);

        browser.Swap(Old);

        Assert.Equal([Warden], browser.Selected);
    }

    [Fact]
    public void Swap_WithoutReplacement_ChangesNothing()
    {
        BaseTypeBrowser browser = new([Relic]);

        browser.Swap(Relic);

        Assert.Equal([Relic], browser.Selected);
    }
}
