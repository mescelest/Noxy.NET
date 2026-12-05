using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class RightSetTest
{
    [Fact]
    public void RightSet_ManageInvitesAlone_HasNoPanelRight_ButCanInvite()
    {
        RightSet set = new(RightEnum.ManageInvites, false);

        Assert.False(set.HasPanelRight);
        Assert.True(set.CanInvite);
        Assert.True(set.HasAny());
    }

    [Theory]
    [InlineData(RightEnum.ManageUsers)]
    [InlineData(RightEnum.ManageRoles)]
    [InlineData(RightEnum.RemoveUsers)]
    public void RightSet_AnyOfUsersRolesRemove_HasPanelRight(RightEnum right)
    {
        RightSet set = new(right, false);

        Assert.True(set.HasPanelRight);
        Assert.False(set.CanInvite);
    }

    [Fact]
    public void RightSet_Administrator_HasEverything()
    {
        RightSet set = new(RightEnum.None, true);

        Assert.True(set.Has(RightEnum.ManageInvites));
        Assert.True(set.Has(RightEnum.ManageUsers));
        Assert.True(set.Has(RightEnum.ManageRoles));
        Assert.True(set.Has(RightEnum.RemoveUsers));
        Assert.True(set.HasPanelRight);
        Assert.True(set.CanInvite);
        Assert.True(set.HasAny());
    }

    [Fact]
    public void RightSet_None_HasNothing()
    {
        Assert.False(RightSet.None.HasAny());
        Assert.False(RightSet.None.Has(RightEnum.ManageUsers));
        Assert.False(RightSet.None.HasPanelRight);
        Assert.False(RightSet.None.CanInvite);
    }

    [Fact]
    public void Has_NeedsEveryFlagAsked()
    {
        RightSet set = new(RightEnum.ManageUsers, false);

        Assert.False(set.Has(RightEnum.ManageUsers | RightEnum.ManageRoles));
        Assert.True(set.Has(RightEnum.ManageUsers));
    }

    [Fact]
    public void FromMask_ReadsTheServersNumber()
    {
        RightSet set = RightSet.FromMask(3, false);

        Assert.True(set.Has(RightEnum.ManageInvites));
        Assert.True(set.Has(RightEnum.ManageUsers));
        Assert.False(set.Has(RightEnum.ManageRoles));
    }
}
