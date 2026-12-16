using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Shared.Server.Persistence;

[Table("ExternalLogin")]
[Index(nameof(Provider), nameof(ProviderKey), IsUnique = true)]
public class TableExternalLogin : BaseTable
{
    [Required]
    public required ExternalLoginProviderEnum Provider { get; set; }

    [Required]
    [MaxLength(128)]
    public required string ProviderKey { get; set; }

    [Required]
    public Guid UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public TableUser? User { get; set; }
}
