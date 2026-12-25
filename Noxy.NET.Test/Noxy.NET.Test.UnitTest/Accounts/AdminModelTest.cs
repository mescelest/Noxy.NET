using Noxy.NET.Accounts.Presentation.Models;

namespace Noxy.NET.Test.Accounts;

public class AdminModelTest
{
    private static ResponseAccess Caller(AppRightEnum rights, bool isAdministrator = false, bool isOwner = false, string? role = "Mine")
    {
        return new() { Email = "me@example.com", Rights = (int)rights, IsAdministrator = isAdministrator, IsOwner = isOwner, RoleName = role, HasAccess = true };
    }

    private static ResponseAppRole Role(string name, AppRightEnum rights = AppRightEnum.None, bool isBuiltIn = false, int users = 0, bool isDefault = false)
    {
        return new() { ID = Guid.NewGuid(), Name = name, Rights = (int)rights, IsBuiltIn = isBuiltIn, UserCount = users, IsDefault = isDefault };
    }

    private static ResponseAppUser User(ResponseAppRole? role, string email = "them@example.com", bool isOwner = false)
    {
        return new() { ID = Guid.NewGuid(), Email = email, RoleID = role?.ID, IsOwner = isOwner };
    }

    [Theory]
    [InlineData(AppRightEnum.None, false, "")]
    [InlineData(AppRightEnum.Invite, false, "")]
    [InlineData(AppRightEnum.ManageUsers, false, "Users,Roles")]
    [InlineData(AppRightEnum.ManageRoles, false, "Roles")]
    [InlineData(AppRightEnum.All, true, "Users,Roles,Settings")]
    public void Sections_FollowTheRights(AppRightEnum rights, bool isAdministrator, string expected)
    {
        Assert.Equal(expected, string.Join(',', AdminSections.For(Caller(rights, isAdministrator), false)));
    }

    [Fact]
    public void TheAccountsTab_IsTheOwnersAlone()
    {
        Assert.Equal([AdminSectionEnum.Accounts], AdminSections.For(Caller(AppRightEnum.All, true, true), true));
        Assert.Empty(AdminSections.For(Caller(AppRightEnum.None), true));
    }

    [Fact]
    public void Users_CannotBeChanged_WhenSelfOwnerOrStronger()
    {
        ResponseAppRole administrator = Role("Administrator", AppRightEnum.All, true);
        ResponseAppRole stronger = Role("Stronger", AppRightEnum.ManageRoles);
        ResponseAppRole plain = Role("User", isBuiltIn: true);
        List<ResponseAppRole> roles = [administrator, stronger, plain];
        ResponseAccess manager = Caller(AppRightEnum.ManageUsers);

        Assert.True(UserListModel.CanChange(User(plain), manager, roles));
        Assert.False(UserListModel.CanChange(User(plain, "me@example.com"), manager, roles));
        Assert.False(UserListModel.CanChange(User(plain, isOwner: true), manager, roles));
        Assert.False(UserListModel.CanChange(User(stronger), manager, roles));
        Assert.False(UserListModel.CanChange(User(administrator), Caller(AppRightEnum.All, true), roles));
        Assert.True(UserListModel.CanChange(User(administrator), Caller(AppRightEnum.All, true, true), roles));
        Assert.Equal([plain], UserListModel.RoleChoices(manager, roles));
    }

    [Fact]
    public void Data_IsDeletedOnlyWithoutARole()
    {
        ResponseAppRole plain = Role("User", isBuiltIn: true);

        Assert.False(UserListModel.CanDeleteData(User(plain), Caller(AppRightEnum.ManageUsers), [plain]));
        Assert.True(UserListModel.CanDeleteData(User(null), Caller(AppRightEnum.ManageUsers), [plain]));
    }

    [Fact]
    public void Roles_SayWhyTheyCannotBeEditedOrDeleted()
    {
        ResponseAccess editor = Caller(AppRightEnum.ManageRoles);

        Assert.Equal(RoleBlockEnum.BuiltIn, RoleListModel.EditBlock(Role("User", isBuiltIn: true), editor));
        Assert.Equal(RoleBlockEnum.Own, RoleListModel.EditBlock(Role("Mine"), editor));
        Assert.Equal(RoleBlockEnum.Stronger, RoleListModel.EditBlock(Role("Big", AppRightEnum.ManageUsers), editor));
        Assert.Equal(RoleBlockEnum.NoRight, RoleListModel.EditBlock(Role("Other"), Caller(AppRightEnum.ManageUsers)));
        Assert.Equal(RoleBlockEnum.IsDefault, RoleListModel.DeleteBlock(Role("Chosen", isDefault: true), editor));
        Assert.Equal(RoleBlockEnum.InUse, RoleListModel.DeleteBlock(Role("Held", users: 1), editor));
        Assert.Null(RoleListModel.DeleteBlock(Role("Free"), editor));
    }
}
