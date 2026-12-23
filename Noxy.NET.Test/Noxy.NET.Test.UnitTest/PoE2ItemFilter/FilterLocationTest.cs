using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Which group and block the address of the page names, and where the links of the sidebar and the editors lead.
public class FilterLocationTest
{
    private static readonly Guid Group = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Block = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Other = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly FilterLocation Overview = new(null, null);
    private static readonly FilterLocation GroupView = new(Group, null);
    private static readonly FilterLocation BlockPage = new(Group, Block);

    #region -- Reading an address --

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("settings")]
    [InlineData("library")]
    [InlineData("library/blocks")]
    [InlineData("library/groups")]
    [InlineData("library/groups/not-a-guid")]
    [InlineData("library/blocks/not-a-guid")]
    [InlineData("group")]
    [InlineData("group/not-a-guid")]
    public void Of_APageThatIsNoEditor_NamesNothing(string path)
    {
        FilterLocation location = FilterLocation.Of(path);

        Assert.Null(location.GroupID);
        Assert.Null(location.BlockID);
    }

    [Fact]
    public void Of_GroupEditor_NamesTheGroup_AndIsFromTheFilterUnlessTheAddressSaysLibrary()
    {
        FilterLocation fromFilter = FilterLocation.Of($"library/groups/{Group}");
        FilterLocation fromLibrary = FilterLocation.Of($"library/groups/{Group}?from=library");

        Assert.Equal(Group, fromFilter.GroupID);
        Assert.Null(fromFilter.BlockID);
        Assert.False(fromFilter.IsFromLibrary);
        Assert.Equal(Group, fromLibrary.GroupID);
        Assert.True(fromLibrary.IsFromLibrary);
    }

    [Fact]
    public void Of_BlockEditor_NamesTheBlock_AndTheGroupItWasOpenedFrom()
    {
        FilterLocation location = FilterLocation.Of($"library/blocks/{Block}?group={Group}");

        Assert.Equal(Group, location.GroupID);
        Assert.Equal(Block, location.BlockID);
        Assert.False(location.IsFromLibrary);
    }

    [Fact]
    public void Of_BlockEditorWithNoGroup_IsFromTheLibrary()
    {
        FilterLocation location = FilterLocation.Of($"library/blocks/{Block}");

        Assert.Null(location.GroupID);
        Assert.Equal(Block, location.BlockID);
        Assert.True(location.IsFromLibrary);
    }

    [Fact]
    public void Of_BlockEditorOfAGroupOfTheLibrary_KeepsBoth()
    {
        FilterLocation location = FilterLocation.Of($"library/blocks/{Block}?group={Group}&from=library");

        Assert.Equal(Group, location.GroupID);
        Assert.Equal(Block, location.BlockID);
        Assert.True(location.IsFromLibrary);
    }

    [Fact]
    public void Of_AGroupInTheAddressThatIsNoGuid_IsNoGroup()
    {
        FilterLocation location = FilterLocation.Of($"library/blocks/{Block}?group=nope");

        Assert.Null(location.GroupID);
        Assert.Equal(Block, location.BlockID);
    }

    [Theory]
    [InlineData("#top")]
    [InlineData("/")]
    public void Of_IgnoresWhatFollowsTheAddress(string tail)
    {
        FilterLocation location = FilterLocation.Of($"library/groups/{Group}{tail}");

        Assert.Equal(Group, location.GroupID);
        Assert.Null(location.BlockID);
    }

    // The addresses from before the editors moved into the library still name the same group and block.
    [Fact]
    public void Of_TheOldAddresses_NameTheSameGroupAndBlock()
    {
        FilterLocation group = FilterLocation.Of($"group/{Group}");
        FilterLocation block = FilterLocation.Of($"group/{Group}/block/{Block}");
        FilterLocation noBlock = FilterLocation.Of($"group/{Group}/block/nope");

        Assert.Equal(new FilterLocation(Group, null), group);
        Assert.Equal(new FilterLocation(Group, Block), block);
        Assert.Equal(new FilterLocation(Group, null), noBlock);
    }

    #endregion -- Reading an address --

    #region -- Building an address --

    [Fact]
    public void GroupPath_AndBlockPath_AreTheAddressesOfTheEditors()
    {
        Assert.Equal($"library/groups/{Group}", FilterLocation.GroupPath(Group));
        Assert.Equal($"library/groups/{Group}?from=library", FilterLocation.GroupPath(Group, true));
        Assert.Equal($"library/blocks/{Block}?group={Group}", FilterLocation.BlockPath(Group, Block));
        Assert.Equal($"library/blocks/{Block}?from=library", FilterLocation.BlockPath(null, Block, true));
        Assert.Equal($"library/blocks/{Block}?group={Group}&from=library", FilterLocation.BlockPath(Group, Block, true));
    }

    [Fact]
    public void TheAddressesBuilt_AreReadBackAsTheyWere()
    {
        Assert.Equal(new FilterLocation(Group, null), FilterLocation.Of(FilterLocation.GroupPath(Group)));
        Assert.Equal(new FilterLocation(Group, null, true), FilterLocation.Of(FilterLocation.GroupPath(Group, true)));
        Assert.Equal(new FilterLocation(Group, Block), FilterLocation.Of(FilterLocation.BlockPath(Group, Block)));
        Assert.Equal(new FilterLocation(Group, Block, true), FilterLocation.Of(FilterLocation.BlockPath(Group, Block, true)));
        Assert.Equal(new FilterLocation(null, Block, true), FilterLocation.Of(FilterLocation.BlockPath(null, Block, true)));
    }

    [Theory]
    [InlineData(LibraryTabEnum.Colors, "library/colors")]
    [InlineData(LibraryTabEnum.Blocks, "library/blocks")]
    [InlineData(LibraryTabEnum.Groups, "library/groups")]
    [InlineData(LibraryTabEnum.Filters, "library/filters")]
    [InlineData(LibraryTabEnum.Trash, "library/trash")]
    public void TabPath_IsTheAddressOfTheTab(LibraryTabEnum tab, string expected)
    {
        Assert.Equal(expected, FilterLocation.TabPath(tab));
    }

    #endregion -- Building an address --

    #region -- Where a link leads --

    // What the sidebar links to: where you already are leads up one level.
    [Fact]
    public void TheLinkOfTheOpenGroup_LeadsUpOneLevel()
    {
        Assert.Equal(string.Empty, GroupView.LinkToGroup(Group));
        Assert.Equal(FilterLocation.GroupPath(Group), BlockPage.LinkToGroup(Group));
    }

    [Fact]
    public void TheLinkOfTheOpenBlock_LeadsToItsGroup()
    {
        Assert.Equal(FilterLocation.GroupPath(Group), BlockPage.LinkToBlock(Group, Block));
    }

    [Fact]
    public void TheLinkOfAnythingElse_OpensIt()
    {
        Assert.Equal(FilterLocation.GroupPath(Group), Overview.LinkToGroup(Group));
        Assert.Equal(FilterLocation.GroupPath(Other), BlockPage.LinkToGroup(Other));
        Assert.Equal(FilterLocation.BlockPath(Group, Block), GroupView.LinkToBlock(Group, Block));
        Assert.Equal(FilterLocation.BlockPath(Group, Other), BlockPage.LinkToBlock(Group, Other));
    }

    [Fact]
    public void IsBlock_NeedsTheBlockAndItsGroup()
    {
        Assert.True(BlockPage.IsBlock(Group, Block));
        Assert.False(BlockPage.IsBlock(Other, Block));
        Assert.False(BlockPage.IsBlock(Group, Other));
        Assert.False(GroupView.IsBlock(Group, Block));
    }

    [Fact]
    public void Up_FromABlock_IsItsGroup_OrTheListOfBlocksWhenItHasNone()
    {
        Assert.Equal(FilterLocation.GroupPath(Group), BlockPage.Up());
        Assert.Equal(FilterLocation.GroupPath(Group, true), new FilterLocation(Group, Block, true).Up());
        Assert.Equal("library/blocks", new FilterLocation(null, Block, true).Up());
    }

    [Fact]
    public void Up_FromAGroup_IsTheOverview_OrTheListOfGroupsWhenItCameFromTheLibrary()
    {
        Assert.Equal(string.Empty, GroupView.Up());
        Assert.Equal("library/groups", new FilterLocation(Group, null, true).Up());
        Assert.Equal(string.Empty, Overview.Up());
    }

    [Theory]
    [InlineData("settings", "")]
    [InlineData("settings/?x=1", "")]
    public void LinkToSettings_FromThem_LeadsToTheOverview(string path, string expected)
    {
        Assert.Equal(expected, FilterLocation.LinkToSettings(path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("library/groups/11111111-1111-1111-1111-111111111111")]
    public void LinkToSettings_FromAnywhereElse_OpensThem(string path)
    {
        Assert.Equal("settings", FilterLocation.LinkToSettings(path));
    }

    [Theory]
    [InlineData("", "search")]
    [InlineData("library", "search")]
    [InlineData("search", "")]
    [InlineData("search?view=mine", "")]
    public void LinkToSearch_LeadsThere_AndBack(string path, string expected)
    {
        Assert.Equal(expected, FilterLocation.LinkToSearch(path));
    }

    [Theory]
    [InlineData("", "library")]
    [InlineData("settings", "library")]
    [InlineData("library", "")]
    [InlineData("library/", "")]
    [InlineData("library/?x=1", "")]
    [InlineData("library/blocks", "")]
    [InlineData("library/trash", "")]
    [InlineData("library/nonsense", "library")]
    public void LinkToLibrary_OpensTheLibrary_AndFromItsPagesLeadsToTheOverview(string path, string expected)
    {
        Assert.Equal(expected, FilterLocation.LinkToLibrary(path));
    }

    [Fact]
    public void LinkToLibrary_FromAnEditorInsideIt_LeadsToTheListOfItsKind()
    {
        Assert.Equal("library/groups", FilterLocation.LinkToLibrary($"library/groups/{Group}"));
        Assert.Equal("library/blocks", FilterLocation.LinkToLibrary($"library/blocks/{Block}?group={Group}"));
    }

    [Fact]
    public void IsLibrary_IsTrueOnTheLibraryAndEveryPageInsideIt()
    {
        Assert.True(FilterLocation.IsLibrary("library"));
        Assert.True(FilterLocation.IsLibrary("library/blocks"));
        Assert.True(FilterLocation.IsLibrary($"library/groups/{Group}"));
        Assert.False(FilterLocation.IsLibrary("settings"));
        Assert.False(FilterLocation.IsLibrary("libraryx"));
        Assert.False(FilterLocation.IsLibrary(string.Empty));
    }

    #endregion -- Where a link leads --

    [Theory]
    [InlineData(ColorTabEnum.All, "library/colors")]
    [InlineData(ColorTabEnum.Text, "library/colors?type=text")]
    public void ColorTabPath_NamesTheSubTabInTheQuery_AndStaysOnTheLibrary(ColorTabEnum tab, string expected)
    {
        Assert.Equal(expected, FilterLocation.ColorTabPath(tab));
        Assert.True(FilterLocation.IsLibraryRoot(expected));
    }
}
