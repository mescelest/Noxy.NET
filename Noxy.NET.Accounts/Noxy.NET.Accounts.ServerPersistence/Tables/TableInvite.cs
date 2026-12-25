using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

[Table("Invite")]
[Index(nameof(CodeHash), IsUnique = true)]
[Index(nameof(CreatedByUserID))]
public class TableInvite : BaseTable
{
    [MaxLength(64)]
    public required string AppKey { get; set; }

    [MaxLength(256)]
    public required string EmailBound { get; set; }

    [MaxLength(64)]
    public required string CodeHash { get; set; }

    public Guid CreatedByUserID { get; set; }

    [ForeignKey(nameof(CreatedByUserID))]
    public TableUser? CreatedByUser { get; set; }

    public DateTime TimeExpires { get; set; }
    public DateTime? TimeRevoked { get; set; }

    // No foreign key: the invite is marked used before the account row is written.
    public Guid? UsedByUserID { get; set; }

    public InviteStatusEnum StatusAt(DateTime now)
    {
        if (UsedByUserID is not null) return InviteStatusEnum.Used;
        if (TimeRevoked is not null) return InviteStatusEnum.Revoked;
        return TimeExpires <= now ? InviteStatusEnum.Expired : InviteStatusEnum.Waiting;
    }
}
