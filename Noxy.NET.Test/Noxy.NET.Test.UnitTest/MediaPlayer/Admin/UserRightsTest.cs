using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class UserRightsTest
{
    [Fact]
    public void Has_NeedsEveryFlag()
    {
        UserRights rights = new(RightEnum.ManageInvites | RightEnum.ManageUsers, false);

        Assert.True(rights.Has(RightEnum.ManageInvites));
        Assert.True(rights.Has(RightEnum.ManageInvites | RightEnum.ManageUsers));
        Assert.False(rights.Has(RightEnum.ManageInvites | RightEnum.RemoveUsers));
    }

    [Fact]
    public void HasAny_NeedsOneFlag()
    {
        UserRights rights = new(RightEnum.ManageUsers, false);

        Assert.True(rights.HasAny(RightEnum.ManageUsers | RightEnum.RemoveUsers));
        Assert.False(rights.HasAny(RightEnum.ManageRoles | RightEnum.RemoveUsers));
    }

    [Fact]
    public void Covers_OnlyRightsWithinItsOwn()
    {
        UserRights rights = new(RightEnum.ManageInvites | RightEnum.ManageUsers, false);

        Assert.True(rights.Covers(RightEnum.ManageInvites));
        Assert.True(rights.Covers(RightEnum.None));
        Assert.False(rights.Covers(RightEnum.ManageInvites | RightEnum.ManageRoles));
    }

    [Fact]
    public void Administrator_HasAndCoversEverything()
    {
        UserRights rights = new(RightEnum.None, true);

        Assert.True(rights.Has(RightEnum.RemoveUsers));
        Assert.True(rights.HasAny(RightEnum.ManageRoles));
        Assert.True(rights.Covers(RightEnum.ManageInvites | RightEnum.RemoveUsers));
    }
}
