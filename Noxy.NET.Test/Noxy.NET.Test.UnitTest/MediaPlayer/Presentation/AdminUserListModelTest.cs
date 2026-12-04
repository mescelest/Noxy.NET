using System.Globalization;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AdminUserListModelTest
{
    private const string CallerEmail = "me@example.com";

    private static ResponseRole Role(string name, RightEnum rights)
    {
        return new() { ID = Guid.CreateVersion7(), Name = name, Rights = (int)rights, UserCount = 0 };
    }

    private static ResponseUser User(UserStateEnum state = UserStateEnum.Active, bool isSuperAdmin = false, bool isCaller = false, DateTime? softRemoveEnds = null)
    {
        return new() { ID = Guid.CreateVersion7(), Email = isCaller ? "ME@example.com" : "a@example.com", State = state, IsSuperAdmin = isSuperAdmin, TimeSoftRemoveEnds = softRemoveEnds };
    }

    [Fact]
    public void RoleChoices_AreOnlyRolesWithinTheCallersRights()
    {
        ResponseRole inside = Role("Inside", RightEnum.ManageInvites);
        ResponseRole equal = Role("Equal", RightEnum.ManageInvites | RightEnum.ManageUsers);
        ResponseRole outside = Role("Outside", RightEnum.ManageInvites | RightEnum.RemoveUsers);
        ResponseRole empty = Role("Empty", RightEnum.None);

        List<ResponseRole> choices = AdminUserListModel.RoleChoicesFor(new(RightEnum.ManageInvites | RightEnum.ManageUsers, false), [inside, equal, outside, empty]);

        Assert.Equal([inside, equal, empty], choices);
    }

    [Fact]
    public void RoleChoices_ForASuperAdmin_AreAllRoles()
    {
        List<ResponseRole> roleList = [Role("A", RightEnum.RemoveUsers), Role("B", RightEnum.ManageRoles)];

        Assert.Equal(roleList, AdminUserListModel.RoleChoicesFor(new(RightEnum.None, true), roleList));
    }

    [Fact]
    public void CanEditRole_NotForSelfOrSuperAdmin()
    {
        Assert.True(AdminUserListModel.CanEditRole(User(), CallerEmail));
        Assert.False(AdminUserListModel.CanEditRole(User(isCaller: true), CallerEmail));
        Assert.False(AdminUserListModel.CanEditRole(User(isSuperAdmin: true), CallerEmail));
        Assert.False(AdminUserListModel.CanEditRole(User(UserStateEnum.HardRemoved), CallerEmail));
        Assert.True(AdminUserListModel.CanEditRole(User(UserStateEnum.SoftRemoved), CallerEmail));
    }

    [Fact]
    public void StateText_PerState()
    {
        DateTime ends = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(PresentationTexts.UserStateActive, AdminUserListModel.StateTextOf(User()));
        Assert.Equal(string.Format(PresentationTexts.UserStateSoftRemoved, ends.ToLocalTime().ToString("d", CultureInfo.CurrentCulture)), AdminUserListModel.StateTextOf(User(UserStateEnum.SoftRemoved, softRemoveEnds: ends)));
        Assert.Equal(PresentationTexts.UserStateSoftRemovedNoDate, AdminUserListModel.StateTextOf(User(UserStateEnum.SoftRemoved)));
        Assert.Equal(PresentationTexts.UserStateHardRemoved, AdminUserListModel.StateTextOf(User(UserStateEnum.HardRemoved)));
    }

    [Fact]
    public void RoleOptionList_StartsWithNoRole_ThenTheChoices()
    {
        ResponseRole a = Role("A", RightEnum.ManageInvites);

        List<(Guid? ID, string Name)> list = AdminUserListModel.RoleOptionListFor(null, [a], [a]);

        Assert.Equal([(null, PresentationTexts.UserNoRole), (a.ID, "A")], list);
    }

    [Fact]
    public void RoleOptionList_KeepsTheCurrentRole_EvenWhenTheCallerCannotGiveIt()
    {
        ResponseRole small = Role("Small", RightEnum.ManageInvites);
        ResponseRole big = Role("Big", RightEnum.RemoveUsers);

        List<(Guid? ID, string Name)> list = AdminUserListModel.RoleOptionListFor(big.ID, [small, big], [small]);

        Assert.Contains((big.ID, "Big"), list);
        Assert.Equal(3, list.Count);
    }
}
