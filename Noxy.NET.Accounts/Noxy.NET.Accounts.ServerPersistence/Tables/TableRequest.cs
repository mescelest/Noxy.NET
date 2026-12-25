using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

[Table("Request")]
[Index(nameof(UserID), nameof(AppKey), IsUnique = true)]
public class TableRequest : BaseTable
{
    public Guid UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public TableUser? User { get; set; }

    [MaxLength(64)]
    public required string AppKey { get; set; }
}
