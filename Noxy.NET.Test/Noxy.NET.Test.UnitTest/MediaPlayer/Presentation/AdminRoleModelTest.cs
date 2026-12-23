using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;
using Noxy.NET.Shared.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AdminRoleModelTest
{
    private static ResponseRole Role(string name = "Helper", RightEnum rights = RightEnum.None, int userCount = 0)
    {
        return new() { ID = Guid.CreateVersion7(), Name = name, Rights = (int)rights, UserCount = userCount };
    }

    [Fact]
    public void RightChoices_DisableRightsTheCallerLacks()
    {
        List<RightChoice> choices = AdminRoleModel.RightChoices(new(RightEnum.ManageInvites | RightEnum.ManageUsers, false));

        Assert.Equal([RightEnum.ManageInvites, RightEnum.ManageUsers, RightEnum.ManageRoles, RightEnum.RemoveUsers], choices.Select(x => x.Right));
        Assert.Equal([true, true, false, false], choices.Select(x => x.IsEnabled));
    }

    [Fact]
    public void RightChoices_ForAnAdministrator_AreAllEnabled()
    {
        Assert.All(AdminRoleModel.RightChoices(new(RightEnum.None, true)), x => Assert.True(x.IsEnabled));
    }

    [Fact]
    public void CanEdit_NotTheCallersOwnRole()
    {
        Assert.False(AdminRoleModel.CanEdit(Role(), "helper"));
        Assert.True(AdminRoleModel.CanEdit(Role(), "Other"));
        Assert.True(AdminRoleModel.CanEdit(Role(), null));
    }

    [Fact]
    public void CanDelete_NotWithUsers_NotTheDefault_NotOwn()
    {
        ResponseRole free = Role();
        ResponseRole inUse = Role(userCount: 2);
        ResponseRole defaultRole = Role();
        ResponseRole own = Role("Mine");

        Assert.True(AdminRoleModel.CanDelete(free, defaultRole.ID, "Mine"));
        Assert.False(AdminRoleModel.CanDelete(inUse, null, "Mine"));
        Assert.False(AdminRoleModel.CanDelete(defaultRole, defaultRole.ID, "Mine"));
        Assert.False(AdminRoleModel.CanDelete(own, null, "Mine"));
    }

    [Fact]
    public void DeleteBlockOf_SaysWhy()
    {
        ResponseRole defaultAndUsed = Role(userCount: 3);

        Assert.Equal(RoleDeleteBlockEnum.IsOwn, AdminRoleModel.DeleteBlockOf(Role("Mine", userCount: 1), null, "Mine"));
        Assert.Equal(RoleDeleteBlockEnum.IsDefault, AdminRoleModel.DeleteBlockOf(defaultAndUsed, defaultAndUsed.ID, null));
        Assert.Equal(RoleDeleteBlockEnum.InUse, AdminRoleModel.DeleteBlockOf(Role(userCount: 1), null, null));
        Assert.Null(AdminRoleModel.DeleteBlockOf(Role(), null, null));
    }

    [Fact]
    public void RightTextList_ListsTheNamesInTheRightOrder()
    {
        ResponseRole role = Role(rights: RightEnum.RemoveUsers | RightEnum.ManageInvites | RightEnum.ManageRoles);

        Assert.Equal([PresentationTexts.RightManageInvites, PresentationTexts.RightManageRoles, PresentationTexts.RightRemoveUsers], AdminRoleModel.RightTextList(role));
    }

    [Fact]
    public void RightTextList_OfARoleWithNoRights_IsEmpty()
    {
        Assert.Empty(AdminRoleModel.RightTextList(Role()));
    }

    [Fact]
    public void FormModelRole_SetsAndClearsRights()
    {
        FormModelRole model = new() { Rights = RightEnum.ManageUsers };

        model.Set(RightEnum.RemoveUsers, true);
        model.Set(RightEnum.ManageUsers, false);

        Assert.Equal(RightEnum.RemoveUsers, model.Rights);
        Assert.True(model.Has(RightEnum.RemoveUsers));
        Assert.False(model.Has(RightEnum.ManageUsers));
    }

    private static List<string> NamesOf(List<ResponseRole> list) => [.. list.Select(x => x.Name)];

    [Fact]
    public void Sorted_ByName_IgnoresCase()
    {
        List<ResponseRole> list = [Role("beta"), Role("Alpha"), Role("gamma")];

        Assert.Equal(["Alpha", "beta", "gamma"], NamesOf(AdminRoleModel.Sorted(list, TableSort<AdminRoleSortEnum>.Of(AdminRoleSortEnum.Name, false))));
    }

    [Fact]
    public void Sorted_ByRights_IsByHowManyRightsTheRoleHolds()
    {
        List<ResponseRole> list = [Role("two", RightEnum.ManageInvites | RightEnum.ManageUsers), Role("none"), Role("one", RightEnum.RemoveUsers)];

        Assert.Equal(["none", "one", "two"], NamesOf(AdminRoleModel.Sorted(list, TableSort<AdminRoleSortEnum>.Of(AdminRoleSortEnum.Rights, false))));
    }

    [Fact]
    public void Sorted_ByUsers_IsByTheNumberOfUsers_AndDescendingReverses()
    {
        List<ResponseRole> list = [Role("a", userCount: 5), Role("b", userCount: 1), Role("c", userCount: 3)];

        Assert.Equal(["b", "c", "a"], NamesOf(AdminRoleModel.Sorted(list, TableSort<AdminRoleSortEnum>.Of(AdminRoleSortEnum.Users, false))));
        Assert.Equal(["a", "c", "b"], NamesOf(AdminRoleModel.Sorted(list, TableSort<AdminRoleSortEnum>.Of(AdminRoleSortEnum.Users, true))));
    }

    [Fact]
    public void Sorted_WithNoSort_KeepsTheServerOrder()
    {
        List<ResponseRole> list = [Role("c"), Role("a")];

        Assert.Equal(["c", "a"], NamesOf(AdminRoleModel.Sorted(list, TableSort<AdminRoleSortEnum>.None)));
    }
}
