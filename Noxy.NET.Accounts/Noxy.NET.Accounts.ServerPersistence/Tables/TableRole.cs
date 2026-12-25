using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

[Table("Role")]
[Index(nameof(AppKey), nameof(Name), IsUnique = true)]
public class TableRole : BaseTable
{
    [MaxLength(64)]
    public required string AppKey { get; set; }

    [ForeignKey(nameof(AppKey))]
    public TableApp? App { get; set; }

    [MaxLength(50)]
    public required string Name { get; set; }

    public AppRightEnum Rights { get; set; }
    public RoleKindEnum Kind { get; set; }
}
