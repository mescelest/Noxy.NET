using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Models.Authentication;

/// <summary>What a user may do right now. An administrator holds every right.</summary>
public record UserRights(RightEnum Rights, bool IsAdministrator)
{
    public static UserRights None { get; } = new(RightEnum.None, false);

    // True when every flag in the given right is held.
    public bool Has(RightEnum right)
    {
        return IsAdministrator || (Rights & right) == right;
    }

    // True when at least one of the flags is held.
    public bool HasAny(RightEnum anyOf)
    {
        return IsAdministrator || (Rights & anyOf) != RightEnum.None;
    }

    // True when every right in the given set is within this user's own: nobody hands out more than they hold.
    public bool Covers(RightEnum rights)
    {
        return IsAdministrator || (rights & ~Rights) == RightEnum.None;
    }
}
