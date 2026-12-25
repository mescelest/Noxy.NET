using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Noxy.NET.MediaPlayer.Persistence.Tables;

/// <summary>A person with something here. The account itself is on the login server; the ID is the one it has there.</summary>
[Table("User")]
public class TableUser : BaseTable
{
    [Required]
    [MaxLength(256)]
    public required string Email { get; set; }
}
