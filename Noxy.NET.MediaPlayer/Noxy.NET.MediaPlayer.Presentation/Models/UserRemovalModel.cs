using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// Which removals the menu of a user row offers. The server refuses the rest.
public static class UserRemovalModel
{
    // Nothing for the caller's own row, for a super admin, for a caller without the right, or for an account that is already hard removed.
    public static List<UserRemovalActionEnum> ActionsFor(ResponseUser user, string callerEmail, RightSet callerRights)
    {
        if (!callerRights.Has(RightEnum.RemoveUsers) || AdminUserListModel.IsCaller(user, callerEmail) || user.IsSuperAdmin) return [];

        return user.State switch
        {
            UserStateEnum.Active => [UserRemovalActionEnum.SoftRemove, UserRemovalActionEnum.HardRemove],
            UserStateEnum.SoftRemoved => [UserRemovalActionEnum.Restore, UserRemovalActionEnum.HardRemove],
            UserStateEnum.HardRemoved => [],
            _ => throw new InvalidEnumArgumentException(nameof(user), (int)user.State, typeof(UserStateEnum))
        };
    }
}
