using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the roles list of the admin page shows and allows, from what the server sent. The server enforces all of it.
public static class AdminRoleModel
{
    // Every right, in the order of the menu.
    public static readonly IReadOnlyList<RightEnum> RightList = [RightEnum.ManageInvites, RightEnum.ManageUsers, RightEnum.ManageRoles, RightEnum.RemoveUsers];

    // The checkboxes of the role dialog: a right the caller does not hold is shown, but cannot be changed (a role only contains rights its editor holds).
    public static List<RightChoice> RightChoices(RightSet callerRights)
    {
        return [.. RightList.Select(x => new RightChoice(x, RightTextOf(x), callerRights.Has(x)))];
    }

    // The names of the rights the role holds, in the order of the menu.
    public static List<string> RightTextList(ResponseRole role)
    {
        return [.. RightList.Where(x => ((RightEnum)role.Rights).HasFlag(x)).Select(RightTextOf)];
    }

    public static string RightTextOf(RightEnum right)
    {
        return right switch
        {
            RightEnum.ManageInvites => PresentationTexts.RightManageInvites,
            RightEnum.ManageUsers => PresentationTexts.RightManageUsers,
            RightEnum.ManageRoles => PresentationTexts.RightManageRoles,
            RightEnum.RemoveUsers => PresentationTexts.RightRemoveUsers,
            _ => throw new InvalidEnumArgumentException(nameof(right), (int)right, typeof(RightEnum))
        };
    }

    // Not the role the caller holds. The role of a super admin is ignored by the server, so it never blocks anything: callerRoleName is then null.
    public static bool CanEdit(ResponseRole role, string? callerRoleName)
    {
        return !IsCallerRole(role, callerRoleName);
    }

    public static bool CanDelete(ResponseRole role, Guid? defaultRoleID, string? callerRoleName)
    {
        return DeleteBlockOf(role, defaultRoleID, callerRoleName) is null;
    }

    // Why the role cannot be deleted, or null when it can.
    public static RoleDeleteBlockEnum? DeleteBlockOf(ResponseRole role, Guid? defaultRoleID, string? callerRoleName)
    {
        if (IsCallerRole(role, callerRoleName)) return RoleDeleteBlockEnum.IsOwn;
        if (role.ID == defaultRoleID) return RoleDeleteBlockEnum.IsDefault;
        if (role.UserCount > 0) return RoleDeleteBlockEnum.InUse;

        return null;
    }

    // The rights answer names the role and has no ID, and role names are unique.
    private static bool IsCallerRole(ResponseRole role, string? callerRoleName)
    {
        return callerRoleName is not null && string.Equals(role.Name, callerRoleName, StringComparison.OrdinalIgnoreCase);
    }
}
