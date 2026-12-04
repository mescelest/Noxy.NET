using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AdminSectionTest
{
    [Theory]
    [InlineData(RightEnum.ManageUsers)]
    [InlineData(RightEnum.RemoveUsers)]
    [InlineData(RightEnum.ManageUsers | RightEnum.RemoveUsers)]
    public void ListFor_UsersWhenManageUsersOrRemoveUsers(RightEnum rights)
    {
        Assert.Contains(AdminSectionEnum.Users, AdminSection.ListFor(new(rights, false)));
    }

    [Fact]
    public void ListFor_RolesOnlyWithManageRoles()
    {
        Assert.Equal([AdminSectionEnum.Roles], AdminSection.ListFor(new(RightEnum.ManageRoles, false)));
        Assert.DoesNotContain(AdminSectionEnum.Roles, AdminSection.ListFor(new(RightEnum.ManageUsers | RightEnum.RemoveUsers, false)));
    }

    // The settings hold the default role (who manages users) and the registration mode (the administrator, which holds every right).
    [Fact]
    public void ListFor_SettingsOnlyWithManageUsers()
    {
        Assert.Equal([AdminSectionEnum.Users, AdminSectionEnum.Settings], AdminSection.ListFor(new(RightEnum.ManageUsers, false)));
        Assert.DoesNotContain(AdminSectionEnum.Settings, AdminSection.ListFor(new(RightEnum.ManageRoles | RightEnum.RemoveUsers | RightEnum.ManageInvites, false)));
        Assert.Contains(AdminSectionEnum.Settings, AdminSection.ListFor(new(RightEnum.None, true)));
    }

    [Fact]
    public void ListFor_ManageInvitesOnly_IsEmpty()
    {
        Assert.Empty(AdminSection.ListFor(new(RightEnum.ManageInvites, false)));
        Assert.Empty(AdminSection.ListFor(RightSet.None));
    }

    [Fact]
    public void FirstFor_FollowsTheRightListOrder()
    {
        Assert.Equal(AdminSectionEnum.Users, AdminSection.FirstFor(new(RightEnum.ManageUsers | RightEnum.ManageRoles, false)));
        Assert.Equal(AdminSectionEnum.Roles, AdminSection.FirstFor(new(RightEnum.ManageRoles, false)));
        Assert.Null(AdminSection.FirstFor(new(RightEnum.ManageInvites, false)));
    }

    [Fact]
    public void ListFor_Administrator_HasAllThree()
    {
        Assert.Equal([AdminSectionEnum.Users, AdminSectionEnum.Roles, AdminSectionEnum.Settings], AdminSection.ListFor(new(RightEnum.None, true)));
    }

    [Fact]
    public void Segment_RoundTripsForEverySection()
    {
        foreach (AdminSectionEnum section in Enum.GetValues<AdminSectionEnum>())
        {
            Assert.Equal(section, AdminSection.FromSegment(AdminSection.SegmentOf(section)));
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Users2")]
    [InlineData("invites")]
    public void FromSegment_ForAnUnknownSegment_IsNull(string? segment)
    {
        Assert.Null(AdminSection.FromSegment(segment));
    }
}
