using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Shared.Server.Persistence;

[Table("User")]
[Index(nameof(Email), IsUnique = true)]
[Index(nameof(State))]
public class TableUser : BaseTable
{
    [Required]
    [MaxLength(256)]
    public required string Email { get; set; }

    public bool IsEmailVerified { get; set; }

    [MaxLength(512)]
    public string? PasswordHash { get; set; }

    public List<TableExternalLogin> ExternalLoginList { get; set; } = [];

    public Guid? RoleID { get; set; }


    public UserStateEnum State { get; set; }

    public DateTime? TimeRemoved { get; set; }

    // No foreign key: the invite is marked used before the account row is written in the same request.
    public Guid? InviteID { get; set; }
}
