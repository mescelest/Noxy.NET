using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

[Table("User")]
[Index(nameof(Email), IsUnique = true)]
public class TableUser : BaseTable
{
    /// <summary>Trimmed and lower case.</summary>
    [MaxLength(256)]
    public required string Email { get; set; }

    public bool IsEmailVerified { get; set; }

    [MaxLength(256)]
    public string? PasswordHash { get; set; }

    public bool IsBanned { get; set; }
}
