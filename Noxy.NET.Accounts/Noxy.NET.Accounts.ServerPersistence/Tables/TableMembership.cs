using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

/// <summary>The person has been in the app. Without a role their role was taken away.</summary>
[Table("Membership")]
[Index(nameof(UserID), nameof(AppKey), IsUnique = true)]
public class TableMembership : BaseTable
{
    public Guid UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public TableUser? User { get; set; }

    [MaxLength(64)]
    public required string AppKey { get; set; }

    public Guid? RoleID { get; set; }

    [ForeignKey(nameof(RoleID))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public TableRole? Role { get; set; }

    public bool IsDataDeleted { get; set; }
}
