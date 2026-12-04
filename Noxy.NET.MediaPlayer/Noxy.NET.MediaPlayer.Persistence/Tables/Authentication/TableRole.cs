using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Persistence.Abstractions.Tables;

namespace Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;

[Table(TableName)]
[Index(nameof(NameKey), IsUnique = true)]
public class TableRole : BaseTable
{
    public const string TableName = "Role";
    public const int MaxNameLength = 50;

    [Required]
    [MaxLength(MaxNameLength)]
    public required string Name { get; set; }

    /// <summary>The name in lower case: roles are unique ignoring case.</summary>
    [Required]
    [MaxLength(MaxNameLength)]
    public required string NameKey { get; set; }

    public RightEnum Rights { get; set; }
}
