using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

[Table("RefreshToken")]
[Index(nameof(TokenHash), IsUnique = true)]
public class TableRefreshToken : BaseTable
{
    public Guid UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public TableUser? User { get; set; }

    [MaxLength(64)]
    public required string AppKey { get; set; }

    [MaxLength(64)]
    public required string TokenHash { get; set; }

    public DateTime TimeExpires { get; set; }
    public DateTime? TimeRevoked { get; set; }
}
