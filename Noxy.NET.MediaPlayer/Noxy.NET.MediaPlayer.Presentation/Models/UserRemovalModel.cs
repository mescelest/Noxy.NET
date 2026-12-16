using System.ComponentModel;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// Which removals the menu of a user row offers, and when they are off. The server refuses what the menu does not.
public static class UserRemovalModel
{
    // The menu is there for a caller with the right, whoever the row is: the removals that go with the state of the account. A caller without the right has no menu.
    public static List<UserRemovalActionEnum> ActionsFor(ResponseUser user, RightSet callerRights)
    {
        if (!callerRights.Has(RightEnum.RemoveUsers)) return [];

        return user.State switch
        {
            UserStateEnum.Active => [UserRemovalActionEnum.SoftRemove, UserRemovalActionEnum.HardRemove],
            UserStateEnum.SoftRemoved => [UserRemovalActionEnum.Restore, UserRemovalActionEnum.HardRemove],
            UserStateEnum.HardRemoved => [UserRemovalActionEnum.HardRemove],
            _ => throw new InvalidEnumArgumentException(nameof(user), (int)user.State, typeof(UserStateEnum))
        };
    }

    // Why the removals of the account are off, or null when they can be used.
    public static UserRemovalBlockEnum? BlockOf(ResponseUser user, string callerEmail)
    {
        if (AdminUserListModel.IsCaller(user, callerEmail)) return UserRemovalBlockEnum.IsOwn;
        if (user.IsAdministrator) return UserRemovalBlockEnum.IsAdministrator;
        if (user.State == UserStateEnum.HardRemoved) return UserRemovalBlockEnum.IsDeleted;

        return null;
    }
}
