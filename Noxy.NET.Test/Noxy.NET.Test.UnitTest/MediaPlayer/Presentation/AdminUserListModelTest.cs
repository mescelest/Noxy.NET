using System.Globalization;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AdminUserListModelTest
{
    private const string CallerEmail = "me@example.com";

    private static ResponseRole Role(string name, RightEnum rights)
    {
        return new() { ID = Guid.CreateVersion7(), Name = name, Rights = (int)rights, UserCount = 0 };
    }

    private static ResponseUser User(UserStateEnum state = UserStateEnum.Active, bool isAdministrator = false, bool isCaller = false, DateTime? softRemoveEnds = null, string? invitedBy = null)
    {
        return new() { ID = Guid.CreateVersion7(), Email = isCaller ? "ME@example.com" : "a@example.com", State = state, IsAdministrator = isAdministrator, TimeSoftRemoveEnds = softRemoveEnds, InvitedByEmail = invitedBy };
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
    public void RoleChoices_ForAnAdministrator_AreAllRoles()
    {
        List<ResponseRole> roleList = [Role("A", RightEnum.RemoveUsers), Role("B", RightEnum.ManageRoles)];

        Assert.Equal(roleList, AdminUserListModel.RoleChoicesFor(new(RightEnum.None, true), roleList));
    }

    [Fact]
    public void CanEditRole_NotForSelfOrAdministrator()
    {
        Assert.True(AdminUserListModel.CanEditRole(User(), CallerEmail));
        Assert.False(AdminUserListModel.CanEditRole(User(isCaller: true), CallerEmail));
        Assert.False(AdminUserListModel.CanEditRole(User(isAdministrator: true), CallerEmail));
        Assert.False(AdminUserListModel.CanEditRole(User(UserStateEnum.HardRemoved), CallerEmail));
        Assert.True(AdminUserListModel.CanEditRole(User(UserStateEnum.SoftRemoved), CallerEmail));
    }

    [Fact]
    public void StateText_PerState_IsOneWord()
    {
        DateTime ends = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(PresentationTexts.UserStateActive, AdminUserListModel.StateTextOf(User()));
        Assert.Equal(PresentationTexts.UserStateSoftRemovedShort, AdminUserListModel.StateTextOf(User(UserStateEnum.SoftRemoved, softRemoveEnds: ends)));
        Assert.Equal(PresentationTexts.UserStateSoftRemovedShort, AdminUserListModel.StateTextOf(User(UserStateEnum.SoftRemoved)));
        Assert.Equal(PresentationTexts.UserStateHardRemovedShort, AdminUserListModel.StateTextOf(User(UserStateEnum.HardRemoved)));
        Assert.DoesNotContain(' ', AdminUserListModel.StateTextOf(User(UserStateEnum.SoftRemoved, softRemoveEnds: ends)));
        Assert.DoesNotContain(' ', AdminUserListModel.StateTextOf(User(UserStateEnum.HardRemoved)));
    }

    [Fact]
    public void StateDetail_PerState_SaysWhenTheRemovedAccountIsDeleted()
    {
        DateTime ends = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(PresentationTexts.UserStateActive, AdminUserListModel.StateDetailOf(User()));
        Assert.Equal(string.Format(PresentationTexts.UserStateSoftRemoved, ends.ToLocalTime().ToString("d", CultureInfo.CurrentCulture)), AdminUserListModel.StateDetailOf(User(UserStateEnum.SoftRemoved, softRemoveEnds: ends)));
        Assert.Equal(PresentationTexts.UserStateSoftRemovedNoDate, AdminUserListModel.StateDetailOf(User(UserStateEnum.SoftRemoved)));
        Assert.Equal(PresentationTexts.UserStateHardRemoved, AdminUserListModel.StateDetailOf(User(UserStateEnum.HardRemoved)));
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


    [Fact]
    public void InvitedByTextOf_IsTheInviter_AndSystemWhenNobodyInvited()
    {
        Assert.Equal("boss@example.com", AdminUserListModel.InvitedByTextOf(User(invitedBy: "boss@example.com")));
        Assert.Equal(PresentationTexts.UserInvitedBySystem, AdminUserListModel.InvitedByTextOf(User()));
        Assert.Equal(PresentationTexts.UserInvitedBySystem, AdminUserListModel.InvitedByTextOf(User(invitedBy: "  ")));
    }

    private static ResponseUser Named(string email, string? role = null, UserStateEnum state = UserStateEnum.Active, bool isAdministrator = false, string? invitedBy = null)
    {
        return new() { ID = Guid.CreateVersion7(), Email = email, RoleName = role, State = state, IsAdministrator = isAdministrator, InvitedByEmail = invitedBy };
    }

    private static List<string> EmailsOf(List<ResponseUser> list) => [.. list.Select(x => x.Email)];

    [Theory]
    [InlineData("", "anna@x.com,bo@x.com")]
    [InlineData("  ANNA ", "anna@x.com")]
    [InlineData("editor", "bo@x.com")]
    [InlineData("nobody", "")]
    public void Matching_LooksInTheEmailAndTheRole_IgnoringCase(string search, string expected)
    {
        List<ResponseUser> list = [Named("anna@x.com"), Named("bo@x.com", "Editor")];

        Assert.Equal(expected, string.Join(',', EmailsOf(AdminUserListModel.Matching(list, search))));
    }

    [Fact]
    public void Sorted_ByEmail_IgnoresCase()
    {
        List<ResponseUser> list = [Named("b@x.com"), Named("A@x.com"), Named("c@x.com")];

        Assert.Equal(["A@x.com", "b@x.com", "c@x.com"], EmailsOf(AdminUserListModel.Sorted(list, TableSort<AdminUserSortEnum>.Of(AdminUserSortEnum.Email, false))));
    }

    [Fact]
    public void Sorted_ByRole_UsesTheTextTheCellShows()
    {
        // An administrator's cell says "Administrator" whatever the role is, and no role says "No role".
        List<ResponseUser> list = [Named("none"), Named("admin", role: "Zed", isAdministrator: true), Named("helper", role: "Helper")];

        Assert.Equal(["admin", "helper", "none"], EmailsOf(AdminUserListModel.Sorted(list, TableSort<AdminUserSortEnum>.Of(AdminUserSortEnum.Role, false))));
    }

    [Fact]
    public void Sorted_ByInvitedBy_UsesTheTextTheCellShows()
    {
        List<ResponseUser> list = [Named("one", invitedBy: "zoe@x.com"), Named("two"), Named("three", invitedBy: "ann@x.com")];

        Assert.Equal(["three", "two", "one"], EmailsOf(AdminUserListModel.Sorted(list, TableSort<AdminUserSortEnum>.Of(AdminUserSortEnum.InvitedBy, false))));
    }

    [Fact]
    public void Sorted_ByState_IsActiveThenSoftRemovedThenHardRemoved()
    {
        List<ResponseUser> list = [Named("hard", state: UserStateEnum.HardRemoved), Named("active"), Named("soft", state: UserStateEnum.SoftRemoved)];

        Assert.Equal(["active", "soft", "hard"], EmailsOf(AdminUserListModel.Sorted(list, TableSort<AdminUserSortEnum>.Of(AdminUserSortEnum.State, false))));
    }

    [Fact]
    public void Sorted_WithNoSort_KeepsTheServerOrder()
    {
        List<ResponseUser> list = [Named("c"), Named("a"), Named("b")];

        Assert.Equal(["c", "a", "b"], EmailsOf(AdminUserListModel.Sorted(list, TableSort<AdminUserSortEnum>.None)));
    }
}
