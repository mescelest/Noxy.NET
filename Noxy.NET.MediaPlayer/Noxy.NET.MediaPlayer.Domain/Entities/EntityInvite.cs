using Noxy.NET.MediaPlayer.Domain.Abstractions.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Entities;

/// <summary>A code for one email address, usable once and only until it expires. Only the hash of the code is stored.</summary>
public class EntityInvite : BaseEntity
{
    /// <summary>The normalized email address the code works for.</summary>
    public required string EmailBound { get; set; }

    public required string CodeHash { get; set; }
    public Guid CreatedByUserID { get; set; }
    public DateTime TimeExpires { get; set; }

    /// <summary>The account created with this invite; null until it is used.</summary>
    public Guid? UsedByUserID { get; set; }

    public DateTime? TimeRevoked { get; set; }

    public InviteStatusEnum StatusAt(DateTime now)
    {
        if (UsedByUserID is not null) return InviteStatusEnum.Used;
        if (TimeRevoked is not null) return InviteStatusEnum.Revoked;
        return TimeExpires <= now ? InviteStatusEnum.Expired : InviteStatusEnum.Waiting;
    }
}
