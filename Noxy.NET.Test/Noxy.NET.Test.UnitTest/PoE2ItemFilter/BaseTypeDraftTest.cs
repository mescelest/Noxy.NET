using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The choices in the base-type dialog, before Apply: nothing reaches the block until then.
public class BaseTypeDraftTest
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Catalog = new Dictionary<string, IReadOnlyList<string>>
    {
        ["Currency"] = ["Exalted Orb", "Divine Orb", "Chaos Orb"],
        ["Omens"] = ["Omen of Light", "Omen of Chaotic Rolling"],
        ["Tablets"] = ["Breach Tablet"]
    };

    [Fact]
    public void ItStartsFromTheBlocksBaseTypes_AndDoesNotChangeTheSetItWasGiven()
    {
        HashSet<string> original = ["Divine Orb"];

        BaseTypeDraft draft = new(original);
        draft.Toggle("Chaos Orb", true);

        Assert.True(draft.IsSelected("Divine Orb"));
        Assert.Single(original);
    }

    [Fact]
    public void Toggle_AddsAndRemoves()
    {
        BaseTypeDraft draft = new([]);

        draft.Toggle("Chaos Orb", true);
        Assert.True(draft.IsSelected("Chaos Orb"));

        draft.Toggle("Chaos Orb", false);
        Assert.False(draft.IsSelected("Chaos Orb"));
    }

    [Fact]
    public void SetAll_SelectsOrClearsEveryItemGiven_AndLeavesTheRest()
    {
        BaseTypeDraft draft = new(["Breach Tablet"]);

        draft.SetAll(Catalog["Currency"], true);
        Assert.Equal(3, draft.CountSelected(Catalog["Currency"]));
        Assert.True(draft.IsSelected("Breach Tablet"));

        draft.SetAll(Catalog["Currency"], false);
        Assert.Equal(0, draft.CountSelected(Catalog["Currency"]));
        Assert.True(draft.IsSelected("Breach Tablet"));
    }

    [Fact]
    public void Reset_ClearsEverything()
    {
        BaseTypeDraft draft = new(["Divine Orb", "Breach Tablet"]);

        draft.Reset();

        Assert.Empty(draft.Selected);
    }

    [Fact]
    public void Filter_KeepsOnlyCategoriesWithAMatch_IgnoringCase()
    {
        BaseTypeDraft draft = new([]) { Search = "chao" };

        IReadOnlyDictionary<string, IReadOnlyList<string>> result = draft.Filter(Catalog);

        Assert.Equal(["Currency", "Omens"], result.Keys.Order());
        Assert.Equal(["Chaos Orb"], result["Currency"]);
        Assert.Equal(["Omen of Chaotic Rolling"], result["Omens"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Filter_WithNoSearch_KeepsEverything(string? search)
    {
        BaseTypeDraft draft = new([]) { Search = search };

        Assert.Equal(3, draft.Filter(Catalog).Count);
        Assert.Equal(3, draft.Filter(Catalog)["Currency"].Count);
    }

    [Fact]
    public void Filter_WithNoMatch_IsEmpty()
    {
        BaseTypeDraft draft = new([]) { Search = "zzz" };

        Assert.Empty(draft.Filter(Catalog));
    }
}
