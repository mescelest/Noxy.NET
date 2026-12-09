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
}
