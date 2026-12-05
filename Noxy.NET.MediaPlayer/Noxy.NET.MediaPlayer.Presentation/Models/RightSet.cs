using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The rights the signed-in user holds, as the app needs to ask about them. An administrator holds every right. The server enforces them all; the app only hides what the user cannot use.
public record RightSet(RightEnum Rights, bool IsAdministrator)
{
    // The rights that have a menu point in the admin panel. ManageInvites is not one of them: invites live in a dialog.
    private const RightEnum PanelRights = RightEnum.ManageUsers | RightEnum.ManageRoles | RightEnum.RemoveUsers;

    public static readonly RightSet None = new(RightEnum.None, false);

    // The rights as the server sends them, a number.
    public static RightSet FromMask(int mask, bool isAdministrator)
    {
        return new((RightEnum)mask, isAdministrator);
    }

    // True when every flag asked for is held.
    public bool Has(RightEnum right)
    {
        return IsAdministrator || (Rights & right) == right;
    }

    public bool HasAny()
    {
        return IsAdministrator || Rights != RightEnum.None;
    }

    // Whether the admin panel has anything for this user.
    public bool HasPanelRight => IsAdministrator || (Rights & PanelRights) != RightEnum.None;

    public bool CanInvite => Has(RightEnum.ManageInvites);
}
