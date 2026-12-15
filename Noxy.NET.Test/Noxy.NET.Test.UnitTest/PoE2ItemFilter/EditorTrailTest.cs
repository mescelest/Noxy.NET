using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The breadcrumbs over an editor say where you came from: the filter, or the library.
public class EditorTrailTest
{
    private static readonly Guid Group = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Block = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static List<string> Texts(IReadOnlyList<Crumb> trail) => [.. trail.Select(x => x.Text)];

    [Fact]
    public void AGroupOpenedFromTheFilter_StartsWithTheFilter()
    {
        IReadOnlyList<Crumb> trail = EditorTrail.Of(new(Group, null), "My filter", "Currency", null);

        Assert.Equal(["My filter", "Currency"], Texts(trail));
        Assert.Equal(string.Empty, trail[0].Href);
        Assert.Null(trail[1].Href);
    }

    [Fact]
    public void AGroupOpenedFromTheLibrary_StartsWithTheLibraryAndItsGroups()
    {
        IReadOnlyList<Crumb> trail = EditorTrail.Of(new(Group, null, true), "My filter", "Currency", null);

        Assert.Equal(["Library", "Groups", "Currency"], Texts(trail));
        Assert.Equal("library", trail[0].Href);
        Assert.Equal("library/groups", trail[1].Href);
        Assert.Null(trail[2].Href);
    }

    [Fact]
    public void ABlockOpenedFromAGroupOfTheFilter_GoesBackToThatGroup()
    {
        IReadOnlyList<Crumb> trail = EditorTrail.Of(new(Group, Block), "My filter", "Currency", "Orbs");

        Assert.Equal(["My filter", "Currency", "Orbs"], Texts(trail));
        Assert.Equal(FilterLocation.GroupPath(Group), trail[1].Href);
        Assert.Null(trail[2].Href);
    }

    [Fact]
    public void ABlockOpenedFromAGroupOfTheLibrary_GoesBackToThatGroupInTheLibrary()
    {
        IReadOnlyList<Crumb> trail = EditorTrail.Of(new(Group, Block, true), "My filter", "Currency", "Orbs");

        Assert.Equal(["Library", "Groups", "Currency", "Orbs"], Texts(trail));
        Assert.Equal(FilterLocation.GroupPath(Group, true), trail[2].Href);
    }

    [Fact]
    public void ABlockOpenedFromTheLibraryAlone_StartsWithTheLibraryAndItsBlocks()
    {
        IReadOnlyList<Crumb> trail = EditorTrail.Of(new(null, Block, true), "My filter", null, "Orbs");

        Assert.Equal(["Library", "Blocks", "Orbs"], Texts(trail));
        Assert.Equal("library/blocks", trail[1].Href);
    }

    [Fact]
    public void ANameThatIsEmpty_ReadsAsUnnamed()
    {
        IReadOnlyList<Crumb> trail = EditorTrail.Of(new(Group, Block), " ", string.Empty, null);

        Assert.Equal(["Unnamed filter", "Unnamed group", "Unnamed block"], Texts(trail));
    }

    [Fact]
    public void NoEditor_IsNoTrail()
    {
        Assert.Empty(EditorTrail.Of(new(null, null), "My filter", null, null));
    }
}
