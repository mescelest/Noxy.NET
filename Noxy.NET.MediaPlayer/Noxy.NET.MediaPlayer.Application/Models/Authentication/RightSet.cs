using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Models.Authentication;

public static class RightSet
{
    /// <summary>Every right there is.</summary>
    public static RightEnum All { get; } = Enum.GetValues<RightEnum>().Aggregate(RightEnum.None, (all, right) => all | right);

    /// <summary>True when the number holds only rights that exist.</summary>
    public static bool IsValid(int rights)
    {
        return rights >= 0 && ((RightEnum)rights & ~All) == RightEnum.None;
    }
}
