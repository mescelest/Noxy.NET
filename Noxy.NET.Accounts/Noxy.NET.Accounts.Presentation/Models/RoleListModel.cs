namespace Noxy.NET.Accounts.Presentation.Models;

public static class RoleListModel
{
    public static RoleBlockEnum? EditBlock(ResponseAppRole role, ResponseAccess caller)
    {
        if (role.IsBuiltIn) return RoleBlockEnum.BuiltIn;
        if (!((AppRightEnum)caller.Rights).HasFlag(AppRightEnum.ManageRoles)) return RoleBlockEnum.NoRight;
        if (!caller.IsOwner && role.Name == caller.RoleName) return RoleBlockEnum.Own;

        return (role.Rights & ~caller.Rights) != 0 ? RoleBlockEnum.Stronger : null;
    }

    public static RoleBlockEnum? DeleteBlock(ResponseAppRole role, ResponseAccess caller)
    {
        if (EditBlock(role, caller) is { } block) return block;
        if (role.IsDefault) return RoleBlockEnum.IsDefault;

        return role.UserCount > 0 ? RoleBlockEnum.InUse : null;
    }

    public static List<ResponseAppRole> DefaultChoices(IEnumerable<ResponseAppRole> roles)
    {
        return [.. roles.Where(x => !UserListModel.IsAdministratorRole(x))];
    }
}
