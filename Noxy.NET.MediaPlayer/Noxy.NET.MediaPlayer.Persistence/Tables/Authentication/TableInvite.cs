using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Persistence.Abstractions.Tables;

namespace Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;

[Table("Invite")]
[Index(nameof(CodeHash), IsUnique = true)]
[Index(nameof(CreatedByUserID))]
public class TableInvite : BaseTable
{
    [Required]
    [MaxLength(256)]
    public required string EmailBound { get; set; }

    [Required]
    [MaxLength(64)]
    public required string CodeHash { get; set; }

    [Required]
    public Guid CreatedByUserID { get; set; }

    [ForeignKey(nameof(CreatedByUserID))]
    public TableUser? CreatedByUser { get; set; }

    [Required]
    public DateTime TimeExpires { get; set; }

    // No foreign key: the invite is marked used before the account row is written in the same request, and a hard removed user keeps its row anyway.
    public Guid? UsedByUserID { get; set; }

    public DateTime? TimeRevoked { get; set; }
}
