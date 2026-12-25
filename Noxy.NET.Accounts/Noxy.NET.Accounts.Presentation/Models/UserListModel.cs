namespace Noxy.NET.Accounts.Presentation.Models;

/// <summary>What may be done with a person, as the server will have it.</summary>
public static class UserListModel
{
    public static bool IsAdministratorRole(ResponseAppRole role) => role.IsBuiltIn && role.Rights == (int)AppRightEnum.All;

    /// <summary>The roles the caller may give.</summary>
    public static List<ResponseAppRole> RoleChoices(ResponseAccess caller, IEnumerable<ResponseAppRole> roles)
    {
        return [.. roles.Where(x => MayHandle(caller, x))];
    }

    public static bool CanChange(ResponseAppUser user, ResponseAccess caller, IEnumerable<ResponseAppRole> roles)
    {
        if (user.IsOwner || string.Equals(user.Email, caller.Email, StringComparison.OrdinalIgnoreCase)) return false;

        return roles.FirstOrDefault(x => x.ID == user.RoleID) is not { } role || MayHandle(caller, role);
    }

    /// <summary>Data is deleted only once the role is taken away.</summary>
    public static bool CanDeleteData(ResponseAppUser user, ResponseAccess caller, IEnumerable<ResponseAppRole> roles)
    {
        return user.RoleID is null && CanChange(user, caller, roles);
    }

    private static bool MayHandle(ResponseAccess caller, ResponseAppRole role)
    {
        return (role.Rights & ~caller.Rights) == 0 && (caller.IsOwner || !IsAdministratorRole(role));
    }
}
