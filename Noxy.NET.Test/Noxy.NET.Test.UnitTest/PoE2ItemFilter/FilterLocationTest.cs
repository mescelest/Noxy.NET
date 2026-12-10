using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Which group and block the address of the page names; the sidebar opens the group and marks the block by it.
public class FilterLocationTest
{
    private static readonly Guid Group = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Block = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("settings")]
    [InlineData("group")]
    [InlineData("group/not-a-guid")]
    public void Of_APageThatIsNoGroup_NamesNothing(string path)
    {
        FilterLocation location = FilterLocation.Of(path);

        Assert.Null(location.GroupID);
        Assert.Null(location.BlockID);
    }

    [Fact]
    public void Of_GroupPage_NamesTheGroup()
    {
        FilterLocation location = FilterLocation.Of($"group/{Group}");

        Assert.Equal(Group, location.GroupID);
        Assert.Null(location.BlockID);
    }

    [Fact]
    public void Of_BlockPage_NamesTheGroupAndTheBlock()
    {
        FilterLocation location = FilterLocation.Of($"group/{Group}/block/{Block}");

        Assert.Equal(Group, location.GroupID);
        Assert.Equal(Block, location.BlockID);
    }

    [Theory]
    [InlineData("?x=1")]
    [InlineData("#top")]
    [InlineData("/")]
    public void Of_IgnoresWhatFollowsThePath(string tail)
    {
        FilterLocation location = FilterLocation.Of($"group/{Group}/block/{Block}{tail}");

        Assert.Equal(Group, location.GroupID);
        Assert.Equal(Block, location.BlockID);
    }

    [Fact]
    public void Of_BlockPartThatIsNoGuid_NamesTheGroupOnly()
    {
        FilterLocation location = FilterLocation.Of($"group/{Group}/block/nope");

        Assert.Equal(Group, location.GroupID);
        Assert.Null(location.BlockID);
    }

    [Fact]
    public void BlockPath_AndGroupPath_AreTheAddressesOfThePages()
    {
        Assert.Equal($"group/{Group}", FilterLocation.GroupPath(Group));
        Assert.Equal($"group/{Group}/block/{Block}", FilterLocation.BlockPath(Group, Block));
    }

    private static readonly Guid Other = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly FilterLocation Overview = new(null, null);
    private static readonly FilterLocation GroupView = new(Group, null);
    private static readonly FilterLocation BlockPage = new(Group, Block);

    // What the sidebar links to: where you already are leads up one level.
    [Fact]
    public void TheLinkOfTheOpenGroup_LeadsUpOneLevel()
    {
        Assert.Equal(string.Empty, GroupView.LinkToGroup(Group));
        Assert.Equal($"group/{Group}", BlockPage.LinkToGroup(Group));
    }

    [Fact]
    public void TheLinkOfTheOpenBlock_LeadsToItsGroup()
    {
        Assert.Equal($"group/{Group}", BlockPage.LinkToBlock(Group, Block));
    }

    [Fact]
    public void TheLinkOfAnythingElse_OpensIt()
    {
        Assert.Equal($"group/{Group}", Overview.LinkToGroup(Group));
        Assert.Equal($"group/{Other}", BlockPage.LinkToGroup(Other));
        Assert.Equal($"group/{Group}/block/{Block}", GroupView.LinkToBlock(Group, Block));
        Assert.Equal($"group/{Group}/block/{Other}", BlockPage.LinkToBlock(Group, Other));
    }

    [Theory]
    [InlineData("", "settings")]
    [InlineData("group/11111111-1111-1111-1111-111111111111", "settings")]
    [InlineData("settings", "")]
    [InlineData("settings/?x=1", "")]
    public void LinkToSettings_OpensTheSettings_AndFromThemLeadsToTheOverview(string path, string expected)
    {
        Assert.Equal(expected, FilterLocation.LinkToSettings(path));
    }
}
