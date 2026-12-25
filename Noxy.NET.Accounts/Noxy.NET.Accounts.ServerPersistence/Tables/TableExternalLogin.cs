using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

[Table("ExternalLogin")]
[Index(nameof(Provider), nameof(ProviderKey), IsUnique = true)]
public class TableExternalLogin : BaseTable
{
    public Guid UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public TableUser? User { get; set; }

    public ExternalLoginProviderEnum Provider { get; set; }

    [MaxLength(256)]
    public required string ProviderKey { get; set; }
}
